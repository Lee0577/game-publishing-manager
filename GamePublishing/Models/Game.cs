using GamePublishing.Models.Contracts;

namespace GamePublishing.Models;

/// <summary>
/// Một game trong danh mục phát hành. Quy tắc dữ liệu nằm trong set của property, constructor
/// và các phương thức Publish, CloseGame, AddRevenue, nên đối tượng luôn hợp lệ.
/// </summary>
public class Game : ITableRow, IEntity
{
    public static readonly int[] AGE_RATINGS = { 0, 12, 16, 18 };

    /// <summary>Tiêu đề cột, cùng thứ tự với ToRow().</summary>
    public static readonly string[] Headers =
    {
        "Mã", "Tên game", "Thể loại", "Tuổi", "Studio", "Hợp đồng", "Trạng thái", "Số giấy phép", "Ngày PH", "Doanh thu"
    };

    private string _title = "";
    private Genre _genre;
    private int _ageRating;
    private Contract _contract = null!;

    public string GameId { get; }

    public string Id => GameId;

    public string Title
    {
        get => _title;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Tên game không được để trống.");
            _title = TextRules.CleanSpaces(value);
        }
    }

    public Genre Genre
    {
        get => _genre;
        set
        {
            if (!Enum.IsDefined(value))
                throw new ArgumentException("Thể loại không hợp lệ.");
            _genre = value;
        }
    }

    public int AgeRating
    {
        get => _ageRating;
        set
        {
            if (!AGE_RATINGS.Contains(value))
                throw new ArgumentException("Độ tuổi chỉ nhận 0, 12, 16 hoặc 18.");
            _ageRating = value;
        }
    }

    public Studio Studio { get; }

    public Contract Contract
    {
        get => _contract;
        set => _contract = value ?? throw new ArgumentException("Game phải có hợp đồng.");
    }

    /// <summary>Chỉ đổi qua Publish và CloseGame.</summary>
    public GameStatus Status { get; private set; }

    /// <summary>Chỉ có sau khi Publish.</summary>
    public string LicenseNo { get; private set; }

    public DateTime ReleaseDate { get; private set; }

    /// <summary>Doanh thu lũy kế; chỉ tăng qua AddRevenue.</summary>
    public decimal Revenue { get; private set; }

    public decimal StudioShare => Contract.CalculatePayout(Revenue);

    /// <summary>Có thể âm khi doanh thu thấp hơn khoản phải trả studio.</summary>
    public decimal PublisherShare => Revenue - StudioShare;

    public string AgeLabel => AgeRating.ToString("00") + "+";

    /// <summary>Tạo game mới ở trạng thái "Chờ cấp phép", doanh thu 0.</summary>
    public Game(string gameId, string title, Genre genre, int ageRating, Studio studio, Contract contract)
    {
        GameId = TextRules.RequireId(gameId, "Mã game");
        Title = title;
        Genre = genre;
        AgeRating = ageRating;
        Studio = studio ?? throw new ArgumentException("Game phải thuộc một studio.");
        Contract = contract;
        Status = GameStatus.Pending;
        LicenseNo = "";
    }

    public void Publish(string licenseNo, DateTime date)
    {
        if (Status != GameStatus.Pending)
            throw new BusinessRuleException("Game đã phát hành hoặc đã đóng.");
        if (string.IsNullOrWhiteSpace(licenseNo))
            throw new ArgumentException("Số giấy phép không được để trống.");
        if (date.Date > DateTime.Today)
            throw new ArgumentException("Ngày phát hành không được sau hôm nay.");
        LicenseNo = licenseNo.Trim().ToUpper();
        ReleaseDate = date.Date;
        Status = GameStatus.Live;
    }

    public void CloseGame()
    {
        if (Status != GameStatus.Live)
            throw new BusinessRuleException("Chỉ đóng được game đang phát hành.");
        Status = GameStatus.Closed;
    }

    public void AddRevenue(decimal amount)
    {
        if (Status == GameStatus.Pending) throw new BusinessRuleException("Game chưa phát hành.");
        if (Status == GameStatus.Closed) throw new BusinessRuleException("Game đã đóng.");
        if (amount <= 0) throw new ArgumentException("Số tiền phải lớn hơn 0.");
        Revenue += amount;
    }

    /// <summary>Đổi tỷ lệ chia; chỉ hợp đồng có tỷ lệ chia mới đổi được.</summary>
    public void ChangeShare(double sharePercent)
    {
        if (Contract is not RevenueShareContract contract)
            throw new BusinessRuleException("Hợp đồng phí cố định không có tỷ lệ chia.");
        contract.SharePercent = sharePercent;
    }

    /// <summary>Gán lại trạng thái đã lưu khi nạp file; không đi qua Publish và AddRevenue.</summary>
    internal void Restore(GameStatus status, string licenseNo, DateTime releaseDate, decimal revenue)
    {
        Status = status;
        LicenseNo = licenseNo;
        ReleaseDate = releaseDate;
        Revenue = revenue;
    }

    public string[] ToRow() => new[]
    {
        GameId, Title, Genre.Display(), AgeLabel, Studio.Name, Contract.TypeName, Status.Display(), LicenseNo,
        Status == GameStatus.Pending ? "" : ReleaseDate.ToString("dd/MM/yyyy"), Revenue.ToString("N0")
    };

    public override string ToString() => $"{GameId} - {Title}";
}
