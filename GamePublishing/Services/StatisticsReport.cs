using GamePublishing.Models;
using GamePublishing.Models.Channels;
using GamePublishing.Models.Contracts;
using GamePublishing.Utils;

namespace GamePublishing.Services;

/// <summary>
/// Các báo cáo tổng hợp viết bằng LINQ. Mỗi hàm chỉ trả về dữ liệu (SheetData), không tự hiển thị,
/// nên một báo cáo vừa đổ lên lưới vừa xuất Excel được.
/// </summary>
public static class StatisticsReport
{
    /// <summary>Tên 9 báo cáo, cùng thứ tự với danh sách chọn trên giao diện.</summary>
    public static readonly string[] Names =
    {
        "Doanh thu theo game", "Doanh thu theo studio", "Doanh thu theo thể loại", "Top N người chơi",
        "Hạng VIP", "Kênh thanh toán", "Phân bố mệnh giá nạp", "Máy chủ theo game", "Người chơi dưới 18 tuổi"
    };

    public static SheetData RevenueByGame(Publisher p)
    {
        var games = p.Games.GetAll().OrderByDescending(g => g.Revenue).ToList();
        var rows = games.Select(g => new[]
        {
            g.GameId, g.Title, g.Contract.TypeName, g.Revenue.ToString("N0"),
            g.StudioShare.ToString("N0"), g.PublisherShare.ToString("N0")
        }).ToList();
        rows.Add(new[]
        {
            "", "TỔNG", "", games.Sum(g => g.Revenue).ToString("N0"),
            games.Sum(g => g.StudioShare).ToString("N0"), games.Sum(g => g.PublisherShare).ToString("N0")
        });
        return new SheetData("ByGame", "Doanh thu theo game",
            new[] { "Mã", "Tên game", "Loại HĐ", "Doanh thu", "Phần studio", "Phần công ty" }, rows);
    }

    public static SheetData RevenueByStudio(Publisher p)
    {
        var rows = p.Games.GetAll()
            .GroupBy(g => g.Studio)
            .OrderByDescending(group => group.Sum(g => g.Revenue))
            .Select(group => new[]
            {
                group.Key.Name,
                group.Count().ToString(),
                group.Sum(g => g.Revenue).ToString("N0"),
                group.Sum(g => g.StudioShare).ToString("N0")
            }).ToList();
        return new SheetData("ByStudio", "Doanh thu theo studio",
            new[] { "Studio", "Số game", "Doanh thu", "Phần studio" }, rows);
    }

    public static SheetData RevenueByGenre(Publisher p)
    {
        decimal total = p.Games.GetAll().Sum(g => g.Revenue);
        var rows = p.Games.GetAll()
            .GroupBy(g => g.Genre)
            .OrderByDescending(group => group.Sum(g => g.Revenue))
            .Select(group => new[]
            {
                group.Key.Display(),
                group.Count().ToString(),
                group.Sum(g => g.Revenue).ToString("N0"),
                Ratio(group.Sum(g => g.Revenue), total, "0.0")
            }).ToList();
        return new SheetData("ByGenre", "Doanh thu theo thể loại",
            new[] { "Thể loại", "Số game", "Doanh thu", "Tỷ trọng" }, rows);
    }

    public static SheetData TopPlayers(Publisher p, int n)
    {
        var top = p.SummarizeAll()
            .Where(s => s.TotalTopUp > 0)
            .OrderByDescending(s => s.TotalTopUp).ThenBy(s => s.Player.PlayerId)
            .Take(n);
        return SheetData.From("TopPlayers", $"Top {n} người chơi nạp nhiều nhất", PlayerSummary.Headers, top);
    }

    public static SheetData VipTiers(Publisher p)
    {
        List<PlayerSummary> all = p.SummarizeAll();
        var rows = PlayerSummary.TIERS.Select(tier =>
        {
            int count = all.Count(s => s.Tier == tier);
            return new[] { tier, count.ToString(), Ratio(count, all.Count, "0.0") };
        }).ToList();
        return new SheetData("VipTiers", "Số người chơi theo hạng VIP",
            new[] { "Hạng", "Số người", "Tỷ lệ" }, rows);
    }

    public static SheetData ChannelStats(Publisher p)
    {
        var rows = p.Channels
            .Select(c => new
            {
                Channel = c,
                Success = c.History.Where(t => t.Status == TransactionStatus.Success).ToList(),
                Rejected = c.History.Count(t => t.Status == TransactionStatus.Rejected)
            })
            .OrderByDescending(x => x.Success.Sum(t => t.Amount))
            .Select(x => new[]
            {
                x.Channel.Name,
                x.Success.Count.ToString(),
                x.Rejected.ToString(),
                x.Success.Sum(t => t.Amount).ToString("N0"),
                x.Success.Sum(t => t.Fee).ToString("N0"),
                Ratio(x.Success.Sum(t => t.Fee), x.Success.Sum(t => t.Amount), "0.0")
            }).ToList();
        return new SheetData("Channels", "Thống kê kênh thanh toán",
            new[] { "Kênh", "Thành công", "Từ chối", "Tổng nạp", "Tổng phí", "Tỷ lệ phí" }, rows);
    }

    public static SheetData TopUpDistribution(Publisher p)
    {
        (string label, decimal min, decimal max)[] buckets =
        {
            ("Dưới 500.000", 0, 500_000),
            ("500.000 đến dưới 5 triệu", 500_000, 5_000_000),
            ("5 đến dưới 20 triệu", 5_000_000, 20_000_000),
            ("Từ 20 triệu", 20_000_000, decimal.MaxValue)
        };
        var amounts = p.AllTransactions()
            .Where(t => t.Status == TransactionStatus.Success)
            .Select(t => t.Amount).ToList();
        var rows = buckets.Select(b =>
        {
            int count = amounts.Count(a => a >= b.min && a < b.max);
            return new[] { b.label, count.ToString(), Ratio(count, amounts.Count, "0"), new string('█', count) };
        }).ToList();
        return new SheetData("Distribution", "Phân bố mệnh giá nạp",
            new[] { "Khoảng tiền", "Số GD", "Tỷ lệ", "Biểu đồ" }, rows);
    }

    public static SheetData ServerStats(Publisher p)
    {
        var rows = p.Games.GetAll().Select(g =>
        {
            var (servers, characters, topUp) = p.ServerLoad(g);
            return new[] { g.ToString(), servers.ToString(), characters.ToString(), topUp.ToString("N0") };
        }).ToList();
        return new SheetData("Servers", "Máy chủ theo game",
            new[] { "Game", "Số máy chủ", "Số nhân vật", "Tổng nạp" }, rows);
    }

    public static SheetData MinorTopUp(Publisher p)
    {
        DateTime now = DateTime.Now;
        var rows = p.Players.Where(x => x.Age < 18)
            .Select(x => new { Player = x, Used = p.TopUpInMonth(x, now.Year, now.Month) })
            .OrderByDescending(x => x.Used)
            .Select(x => new[]
            {
                x.Player.PlayerId, x.Player.FullName, x.Player.Age.ToString(), x.Used.ToString("N0"),
                Math.Max(0, PaymentChannel.MINOR_MONTHLY_LIMIT - x.Used).ToString("N0")
            }).ToList();
        return new SheetData("Minors", $"Người chơi dưới 18 tuổi, tháng {now:MM/yyyy}",
            new[] { "Mã", "Họ tên", "Tuổi", "Đã nạp trong tháng", "Còn lại" }, rows);
    }

    /// <summary>Bảng hợp đồng của mọi game, một bảng chung cho cả 3 loại hợp đồng.</summary>
    public static SheetData Contracts(Publisher p)
    {
        var rows = p.Games.GetAll()
            .Select(g => new[] { g.GameId, g.Title }.Concat(g.Contract.ToRow()).ToArray()).ToList();
        return new SheetData("Contract", "Bảng hợp đồng",
            new[] { "Mã game", "Tên game" }.Concat(Contract.Headers).ToArray(), rows);
    }

    /// <summary>Ghi cả 9 báo cáo vào một file, mỗi báo cáo một sheet.</summary>
    public static string ExportAll(Publisher p, int topN = 10) =>
        ExcelExporter.ExportSheets("Report_All.xlsx",
            RevenueByGame(p), RevenueByStudio(p), RevenueByGenre(p), TopPlayers(p, topN), VipTiers(p),
            ChannelStats(p), TopUpDistribution(p), ServerStats(p), MinorTopUp(p));

    /// <summary>Ghi dữ liệu đang hiển thị trên các lưới vào một file 8 sheet để đọc, in.</summary>
    public static string ExportData(Publisher p) =>
        ExcelExporter.ExportSheets("GamePublishing_Stage04.xlsx",
            SheetData.From("Game", "Danh sách game", Game.Headers, p.Games.GetAll()),
            SheetData.From("Studio", "Danh sách studio", Studio.Headers, p.Studios.GetAll()),
            Contracts(p),
            SheetData.From("Player", "Danh sách người chơi", Player.Headers, p.Players.GetAll()),
            SheetData.From("Server", "Danh sách máy chủ", Server.Headers, p.Servers),
            SheetData.From("Character", "Danh sách nhân vật", Character.Headers, p.Servers.SelectMany(s => s.Characters)),
            SheetData.From("Channel", "Kênh thanh toán", PaymentChannel.Headers, p.Channels),
            SheetData.From("Transaction", "Lịch sử giao dịch", Transaction.Headers, p.AllTransactions()));

    private static string Ratio(decimal part, decimal total, string format) =>
        (total == 0 ? 0 : part * 100 / total).ToString(format) + "%";
}
