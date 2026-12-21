using GamePublishing.Models;
using GamePublishing.Models.Channels;

namespace GamePublishing.Services;

/// <summary>
/// Công ty phát hành: giữ toàn bộ dữ liệu và các quy tắc cần nhìn nhiều đối tượng cùng lúc
/// (số nhân vật trong một game, cấm xóa khi còn tham chiếu, tổng nạp trong tháng).
/// </summary>
public class Publisher
{
    public const int MAX_CHARACTERS_PER_GAME = 2;

    private readonly Repository<Server> _servers = new("Máy chủ");
    private readonly Repository<PaymentChannel> _channels = new("Kênh thanh toán");

    public string Name { get; }

    public Repository<Game> Games { get; } = new("Game");

    public Repository<Studio> Studios { get; } = new("Studio");

    public Repository<Player> Players { get; } = new("Người chơi");

    public IReadOnlyList<Server> Servers => _servers.GetAll();

    public IReadOnlyList<PaymentChannel> Channels => _channels.GetAll();

    public Publisher(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Tên công ty không được để trống.");
        Name = name.Trim();
        PaymentChannel[] channels =
        {
            new ScratchCardChannel(), new EWalletChannel(), new BankChannel(), new AppStoreChannel()
        };
        foreach (PaymentChannel channel in channels)
        {
            channel.AttachTo(this);
            _channels.Add(channel);
        }
    }

    public Server GetServer(string id) => _servers.Get(id);

    public PaymentChannel GetChannel(string id) => _channels.Get(id);

    public Character GetCharacter(string serverId, string playerId) =>
        GetServer(serverId).FindCharacter(playerId) ?? throw new NotFoundException("Nhân vật", playerId);

    public Server OpenServer(string serverId, string name, Game game, DateTime openDate, int capacity)
    {
        if (game.Status != GameStatus.Live)
            throw new BusinessRuleException("Chỉ mở máy chủ cho game đang phát hành.");
        var server = new Server(serverId, name, game, openDate, capacity);
        _servers.Add(server);
        return server;
    }

    /// <summary>Dựng lại máy chủ đã lưu khi nạp file: game đã đóng vẫn còn máy chủ nên chỉ kiểm tra trùng mã.</summary>
    internal Server RestoreServer(string serverId, string name, Game game, DateTime openDate, int capacity)
    {
        var server = new Server(serverId, name, game, openDate, capacity);
        _servers.Add(server);
        return server;
    }

    public void RemoveServer(string id)
    {
        Server server = GetServer(id);
        if (server.Count > 0)
            throw new BusinessRuleException("Máy chủ còn nhân vật, không thể xóa.");
        if (_servers.Where(s => s.MergedInto == server).Count > 0)
            throw new BusinessRuleException("Máy chủ đang là đích gộp của máy chủ khác, không thể xóa.");
        _servers.Remove(id);
    }

    public List<Server> ServersOf(Game game) => _servers.Where(s => s.Game == game);

    public Character CreateCharacter(Player player, Server server, string nickname)
    {
        Game game = server.Game;
        if (game.Status != GameStatus.Live)
            throw new BusinessRuleException("Chỉ tạo nhân vật trong game đang phát hành.");
        if (CharactersOf(player).Count(c => c.Server.Game == game) >= MAX_CHARACTERS_PER_GAME)
            throw new BusinessRuleException(
                $"{player.FullName} đã có {MAX_CHARACTERS_PER_GAME} nhân vật trong game {game.Title} (tối đa {MAX_CHARACTERS_PER_GAME}).");
        return server.CreateCharacter(player, nickname);
    }

    /// <summary>Giao dịch bị từ chối vẫn trỏ tới nhân vật, nên kiểm tra trên lịch sử chứ không chỉ tổng nạp.</summary>
    public void RemoveCharacter(string serverId, string playerId)
    {
        Character character = GetCharacter(serverId, playerId);
        if (AllTransactions().Any(t => t.Character == character))
            throw new BusinessRuleException("Nhân vật đã có giao dịch nạp, không thể xóa.");
        character.Server.RemoveCharacter(playerId);
    }

    public void RemoveGame(string id)
    {
        Game game = Games.Get(id);
        if (ServersOf(game).Count > 0)
            throw new BusinessRuleException("Game đang có máy chủ, không thể xóa.");
        Games.Remove(id);
    }

    public void RemoveStudio(string id)
    {
        Studio studio = Studios.Get(id);
        if (Games.Where(g => g.Studio == studio).Count > 0)
            throw new BusinessRuleException("Studio đang có game, không thể xóa.");
        Studios.Remove(id);
    }

    public void RemovePlayer(string id)
    {
        Player player = Players.Get(id);
        if (CharactersOf(player).Count > 0)
            throw new BusinessRuleException("Người chơi đã có nhân vật, không thể xóa (hãy khóa tài khoản).");
        Players.Remove(id);
    }

    public List<Character> CharactersOf(Player player) =>
        Servers.SelectMany(s => s.Characters).Where(c => c.Player == player).ToList();

    public List<Transaction> AllTransactions() =>
        Channels.SelectMany(c => c.History).OrderBy(t => t.TransactionId).ToList();

    public decimal TopUpInMonth(Player player, int year, int month) =>
        Channels.SelectMany(c => c.History)
            .Where(t => t.Status == TransactionStatus.Success && t.Character.Player == player
                        && t.Time.Year == year && t.Time.Month == month)
            .Sum(t => t.Amount);

    public PlayerSummary Summarize(Player player) => new(player, CharactersOf(player));

    public List<PlayerSummary> SummarizeAll() =>
        Players.GetAll().Select(Summarize)
            .OrderByDescending(s => s.TotalTopUp).ThenBy(s => s.Player.PlayerId).ToList();

    public (int servers, int characters, decimal topUp) ServerLoad(Game game)
    {
        List<Server> servers = ServersOf(game);
        return (servers.Count, servers.Sum(s => s.Count), servers.Sum(s => s.TotalTopUp));
    }
}
