namespace GamePublishing.Models;

/// <summary>Nhân vật của một người chơi trên một máy chủ. Chỉ Server tạo được (constructor internal).</summary>
public class Character : ITableRow
{
    public const int MIN_NICKNAME = 3;
    public const int MAX_NICKNAME = 16;

    public static readonly string[] Headers =
    {
        "Biệt danh", "Mã NC", "Người chơi", "Máy chủ", "Game", "Ngày tạo", "Tổng nạp", "Số lần nạp", "Nạp gần nhất"
    };

    public Player Player { get; }

    public Server Server { get; }

    public string Nickname { get; }

    public DateTime CreatedAt { get; }

    public decimal TotalTopUp { get; private set; }

    public int TopUpCount { get; private set; }

    /// <summary>null nghĩa là chưa nạp lần nào.</summary>
    public DateTime? LastTopUp { get; private set; }

    internal Character(Player player, Server server, string nickname, DateTime? createdAt = null)
    {
        string name = (nickname ?? "").Trim();
        if (name.Length < MIN_NICKNAME || name.Length > MAX_NICKNAME || name.Any(char.IsWhiteSpace))
            throw new ArgumentException("Biệt danh phải dài 3 – 16 ký tự và không có khoảng trắng.");
        Player = player;
        Server = server;
        Nickname = name;
        CreatedAt = createdAt ?? DateTime.Now;
    }

    internal void AddTopUp(decimal amount, DateTime time)
    {
        TotalTopUp += amount;
        TopUpCount++;
        LastTopUp = time;
    }

    public string[] ToRow() => new[]
    {
        Nickname, Player.PlayerId, Player.FullName, Server.ServerId, Server.Game.Title,
        CreatedAt.ToString("dd/MM/yyyy"), TotalTopUp.ToString("N0"), TopUpCount.ToString(),
        LastTopUp?.ToString("dd/MM/yyyy HH:mm") ?? ""
    };

    public override string ToString() => $"{Nickname} ({Player.PlayerId} {Player.FullName}, {Server.ServerId})";
}
