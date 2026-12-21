namespace GamePublishing.Models;

/// <summary>Số liệu tổng hợp của một người chơi trên mọi nhân vật; chỉ tính toán, không lưu dữ liệu gốc.</summary>
public class PlayerSummary : ITableRow
{
    /// <summary>Cấp VIP thấp nhất được nhận quà (hạng Vàng).</summary>
    public const int GIFT_LEVEL = 3;

    public static readonly string[] Headers = { "Mã", "Họ tên", "Nhân vật", "Game", "Tổng nạp", "Hạng" };

    /// <summary>Các hạng VIP từ cao xuống thấp.</summary>
    public static readonly string[] TIERS = { "Kim cương", "Vàng", "Bạc", "Đồng", "Thường" };

    private readonly List<Character> _characters;

    public Player Player { get; }

    public IReadOnlyList<Character> Characters => _characters.AsReadOnly();

    public int CharacterCount => _characters.Count;

    public int GameCount => _characters.Select(c => c.Server.Game).Distinct().Count();

    public decimal TotalTopUp => _characters.Sum(c => c.TotalTopUp);

    public string Tier => Rank(TotalTopUp).tier;

    public int Level => Rank(TotalTopUp).level;

    public bool EligibleForGift => Level >= GIFT_LEVEL && !Player.IsLocked;

    public PlayerSummary(Player player, IEnumerable<Character> characters)
    {
        Player = player;
        _characters = characters.Where(c => c.Player == player).ToList();
    }

    public static (string tier, int level) Rank(decimal total)
    {
        if (total >= 50_000_000m) return ("Kim cương", 4);
        if (total >= 20_000_000m) return ("Vàng", 3);
        if (total >= 5_000_000m) return ("Bạc", 2);
        if (total >= 1_000_000m) return ("Đồng", 1);
        return ("Thường", 0);
    }

    public string[] ToRow() => new[]
    {
        Player.PlayerId, Player.FullName, CharacterCount.ToString(), GameCount.ToString(),
        TotalTopUp.ToString("N0"), Tier
    };
}
