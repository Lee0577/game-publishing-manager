namespace GamePublishing.Models;

/// <summary>Một máy chủ của game; sở hữu các nhân vật tạo trên nó. Chỉ Publisher tạo được.</summary>
public class Server : ITableRow, IEntity
{
    public const int MIN_CAPACITY = 10;
    public const int MAX_CAPACITY = 100_000;

    public static readonly string[] Headers =
    {
        "Mã", "Tên", "Game", "Ngày mở", "Sức chứa", "Nhân vật", "Tổng nạp", "Gộp vào"
    };

    private readonly List<Character> _characters = new();
    private string _name = "";
    private int _capacity;

    public string ServerId { get; }

    public string Id => ServerId;

    public string Name
    {
        get => _name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Tên máy chủ không được để trống.");
            _name = TextRules.CleanSpaces(value);
        }
    }

    public Game Game { get; }

    public DateTime OpenDate { get; }

    public int Capacity
    {
        get => _capacity;
        set
        {
            if (value < MIN_CAPACITY || value > MAX_CAPACITY)
                throw new ArgumentException("Sức chứa phải từ 10 đến 100.000.");
            if (value < _characters.Count)
                throw new ArgumentException("Sức chứa không được nhỏ hơn số nhân vật đang có.");
            _capacity = value;
        }
    }

    /// <summary>Máy chủ mà máy chủ này đã gộp vào; null nếu chưa gộp.</summary>
    public Server? MergedInto { get; private set; }

    /// <summary>Máy chủ cuối cùng của chuỗi gộp; máy chủ chưa gộp trả về chính nó.</summary>
    public Server Current => MergedInto == null ? this : MergedInto.Current;

    public bool IsMerged => MergedInto != null;

    public bool IsFull => _characters.Count >= Capacity;

    public int Count => _characters.Count;

    public decimal TotalTopUp => _characters.Sum(c => c.TotalTopUp);

    public IReadOnlyList<Character> Characters => _characters.AsReadOnly();

    internal Server(string serverId, string name, Game game, DateTime openDate, int capacity)
    {
        ServerId = TextRules.RequireId(serverId, "Mã máy chủ");
        Name = name;
        Game = game ?? throw new ArgumentException("Máy chủ phải thuộc một game.");
        if (openDate.Date < game.ReleaseDate.Date)
            throw new ArgumentException("Ngày mở máy chủ không được trước ngày phát hành game.");
        OpenDate = openDate.Date;
        Capacity = capacity;
    }

    internal Character CreateCharacter(Player player, string nickname)
    {
        if (IsMerged)
            throw new BusinessRuleException($"Máy chủ đã gộp vào {MergedInto!.ServerId}.");
        if (player.IsLocked)
            throw new BusinessRuleException("Tài khoản đang bị khóa.");
        if (player.Age < Game.AgeRating)
            throw new BusinessRuleException($"{player.FullName} chưa đủ {Game.AgeRating} tuổi để chơi {Game.Title}.");
        if (FindCharacter(player.PlayerId) != null)
            throw new BusinessRuleException($"{player.FullName} đã có nhân vật trên máy chủ này.");
        if (IsFull)
            throw new BusinessRuleException("Máy chủ đã đầy.");
        return AddCharacter(new Character(player, this, nickname));
    }

    /// <summary>Dựng lại nhân vật đã lưu khi nạp file: chỉ kiểm tra trùng, không kiểm tra trạng thái.</summary>
    internal Character RestoreCharacter(Player player, string nickname, DateTime createdAt)
    {
        if (FindCharacter(player.PlayerId) != null)
            throw new BusinessRuleException($"{player.FullName} đã có nhân vật trên máy chủ này.");
        return AddCharacter(new Character(player, this, nickname, createdAt));
    }

    public Character? FindCharacter(string playerId)
    {
        string key = (playerId ?? "").Trim();
        return _characters.FirstOrDefault(c => c.Player.PlayerId.Equals(key, StringComparison.OrdinalIgnoreCase));
    }

    public void RemoveCharacter(string playerId)
    {
        Character character = FindCharacter(playerId) ?? throw new NotFoundException("Nhân vật", playerId);
        if (character.TopUpCount > 0)
            throw new BusinessRuleException("Nhân vật đã có giao dịch nạp, không thể xóa.");
        _characters.Remove(character);
    }

    public void MergeInto(Server target)
    {
        if (IsMerged)
            throw new BusinessRuleException($"Máy chủ đã gộp vào {MergedInto!.ServerId}.");
        if (target == this)
            throw new ArgumentException("Không thể gộp máy chủ vào chính nó.");
        if (target.Game != Game)
            throw new ArgumentException("Hai máy chủ phải thuộc cùng một game.");
        for (Server? step = target; step != null; step = step.MergedInto)
        {
            if (step == this)
                throw new ArgumentException("Tạo vòng lặp gộp máy chủ, không hợp lệ.");
        }
        MergedInto = target;
    }

    public string[] ToRow() => new[]
    {
        ServerId, Name, Game.Title, OpenDate.ToString("dd/MM/yyyy"), Capacity.ToString("N0"),
        Count.ToString(), TotalTopUp.ToString("N0"), MergedInto?.ServerId ?? ""
    };

    public override string ToString() => $"{ServerId} - {Name}";

    private Character AddCharacter(Character character)
    {
        if (_characters.Any(c => c.Nickname.Equals(character.Nickname, StringComparison.OrdinalIgnoreCase)))
            throw new BusinessRuleException($"Biệt danh '{character.Nickname}' đã có trên máy chủ này.");
        _characters.Add(character);
        return character;
    }
}
