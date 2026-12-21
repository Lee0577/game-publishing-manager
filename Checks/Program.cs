using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using GamePublishing.Data;
using GamePublishing.Models;
using GamePublishing.Services;
using GamePublishing.Utils;

Console.OutputEncoding = Encoding.UTF8;
CultureInfo.CurrentCulture = new CultureInfo("vi-VN");
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture;

int passed = 0, failed = 0;
string work = Path.Combine(Path.GetTempPath(), "gamepublishing_checks_" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(work);
string dataFile = Path.Combine(work, "data.xlsx");

void Expect(bool condition, string detail)
{
    if (!condition) throw new Exception(detail);
}

void Same(string actual, string expected)
{
    if (actual != expected) throw new Exception($"nhận \"{actual}\", mong đợi \"{expected}\"");
}

string Throws<T>(Action action) where T : Exception
{
    try
    {
        action();
    }
    catch (T ex) when (ex.GetType() == typeof(T))
    {
        return ex.Message;
    }
    throw new Exception($"không ném {typeof(T).Name}");
}

void Case(string id, string name, Func<string> body)
{
    try
    {
        string detail = body();
        passed++;
        Console.WriteLine($"[DAT] {id} {name} | {detail}");
    }
    catch (Exception ex)
    {
        failed++;
        Console.WriteLine($"[SAI] {id} {name} | {ex.GetType().Name}: {ex.Message}");
    }
}

string Row(SheetData data, int index) => string.Join(" | ", data.Rows[index]);

string Rows(SheetData data) => string.Join(" ; ", data.Rows.Select(r => string.Join(" | ", r)));

void EditCell(string path, string sheet, string address, XLCellValue value)
{
    using var wb = new XLWorkbook(path);
    wb.Worksheet(sheet).Cell(address).Value = value;
    wb.Save();
}

Publisher p = SampleData.CreatePublisher();

Case("S3-01", "Xếp hạng nạp", () =>
{
    string all = string.Join(" ; ", p.SummarizeAll().Select(s => $"{s.Player.PlayerId} {s.TotalTopUp:N0} {s.Tier}"));
    Same(all, "P004 60.000.000 Kim cương ; P001 27.000.000 Vàng ; P002 3.500.000 Đồng ; P003 700.000 Thường ; P005 100.000 Thường ; P006 0 Thường");
    PlayerSummary p1 = p.Summarize(p.Players.Get("P001"));
    Expect(p1.CharacterCount == 3 && p1.GameCount == 3, "P001 phải có 3 nhân vật, 3 game");
    return all;
});

Case("S3-02", "Bảng doanh thu", () =>
{
    SheetData data = StatisticsReport.RevenueByGame(p);
    Same(Row(data, 0), "G001 | Kiếm Vũ Giang Hồ | Chia doanh thu | 2.423.540.000 | 727.062.000 | 1.696.478.000");
    Same(Row(data, 1), "G002 | Đại Chiến Tam Quốc | Phí cố định | 1.505.117.000 | 500.000.000 | 1.005.117.000");
    Same(Row(data, 2), "G003 | Biệt Đội Thép | Bảo đảm tối thiểu | 860.740.000 | 400.000.000 | 460.740.000");
    Same(Row(data, 4), " | TỔNG |  | 4.789.397.000 | 1.627.062.000 | 3.162.335.000");
    return Row(data, 4);
});

Case("S3-03", "Tạo nhân vật chưa đủ tuổi", () =>
    Same2(Throws<BusinessRuleException>(() => p.CreateCharacter(p.Players.Get("P005"), p.GetServer("G001-S01"), "MaiKiem")),
        "Võ Ngọc Mai chưa đủ 16 tuổi để chơi Kiếm Vũ Giang Hồ."));

Case("S3-04", "Quá 2 nhân vật trong một game", () =>
    Same2(Throws<BusinessRuleException>(() => p.CreateCharacter(p.Players.Get("P002"), p.GetServer("G001-S03"), "HaBa")),
        "Trần Thu Hà đã có 2 nhân vật trong game Kiếm Vũ Giang Hồ (tối đa 2)."));

Case("S3-05", "Hạn mức người chơi dưới 18 tuổi", () =>
{
    Transaction tx = p.GetChannel("CARD").Process(p.GetCharacter("G001-S02", "P003"), 500_000m);
    Expect(tx.TransactionId == "TX0010", "mã " + tx.TransactionId);
    Expect(tx.Status == TransactionStatus.Rejected, "trạng thái " + tx.Status);
    Same(tx.Note, "Người chơi dưới 18 tuổi chỉ được nạp tối đa 1.000.000 đ mỗi tháng (đã nạp 700.000).");
    Expect(p.GetChannel("CARD").History.Contains(tx), "giao dịch bị từ chối phải có trong lịch sử");
    return tx.Note;
});

Case("S3-06", "Nạp thẻ cào 200.000 cho HuyLong", () =>
{
    Transaction tx = p.GetChannel("CARD").Process(p.GetCharacter("G001-S02", "P003"), 200_000m);
    Expect(tx.Status == TransactionStatus.Success && tx.Fee == 30_000m && tx.Net == 170_000m, $"phí {tx.Fee:N0}, thực nhận {tx.Net:N0}");
    Expect(p.GetCharacter("G001-S02", "P003").TotalTopUp == 700_000m, "tổng nạp HuyLong");
    Expect(p.Games.Get("G001").Revenue == 2_423_710_000m, "doanh thu G001 " + p.Games.Get("G001").Revenue.ToString("N0"));
    return $"phí {tx.Fee:N0}, thực nhận {tx.Net:N0}, doanh thu G001 {p.Games.Get("G001").Revenue:N0}";
});

Case("S3-07", "Tài khoản bị khóa không nạp được", () =>
{
    Transaction tx = p.GetChannel("WALLET").Process(p.GetCharacter("G001-S03", "P006"), 100_000m);
    Expect(tx.Status == TransactionStatus.Rejected, "trạng thái " + tx.Status);
    Same(tx.Note, "Tài khoản đang bị khóa.");
    return tx.Note;
});

Case("S3-08", "Gộp máy chủ", () =>
{
    Server s2 = p.GetServer("G001-S02"), s3 = p.GetServer("G001-S03");
    s3.MergeInto(s2);
    Expect(s3.MergedInto == s2 && s3.Current == s2, "S03 phải gộp vào S02");
    string loop = Throws<ArgumentException>(() => s2.MergeInto(s3));
    Same(loop, "Tạo vòng lặp gộp máy chủ, không hợp lệ.");
    string merged = Throws<BusinessRuleException>(() => p.CreateCharacter(p.Players.Get("P001"), s3, "QuanBa"));
    Same(merged, "Máy chủ đã gộp vào G001-S02.");
    return loop + " " + merged;
});

Case("S3-09", "Cấm xóa khi còn tham chiếu", () =>
{
    string game = Throws<BusinessRuleException>(() => p.RemoveGame("G001"));
    string player = Throws<BusinessRuleException>(() => p.RemovePlayer("P001"));
    string character = Throws<BusinessRuleException>(() => p.RemoveCharacter("G001-S01", "P001"));
    string studio = Throws<BusinessRuleException>(() => p.RemoveStudio("ST01"));
    Same(game, "Game đang có máy chủ, không thể xóa.");
    Same(player, "Người chơi đã có nhân vật, không thể xóa (hãy khóa tài khoản).");
    Same(character, "Nhân vật đã có giao dịch nạp, không thể xóa.");
    return $"{game} {player} {character} {studio}";
});

Case("S2-01", "Phí ngân hàng tối thiểu, mệnh giá thẻ sai, game chưa phát hành", () =>
{
    Publisher q = SampleData.CreatePublisher();
    Transaction bank = q.GetChannel("BANK").Process(q.GetCharacter("G003-S01", "P001"), 100_000m);
    Expect(bank.Fee == 3_300m && bank.Net == 96_700m, $"phí ngân hàng {bank.Fee:N0}");
    Transaction card = q.GetChannel("CARD").Process(q.GetCharacter("G002-S01", "P001"), 30_000m);
    Same(card.Note, "Mệnh giá thẻ không hợp lệ.");
    Same(Throws<BusinessRuleException>(() => q.Games.Get("G002").ChangeShare(40)), "Hợp đồng phí cố định không có tỷ lệ chia.");
    Same(Throws<BusinessRuleException>(() => q.OpenServer("G004-S01", "Thử", q.Games.Get("G004"), DateTime.Today, 100)),
        "Chỉ mở máy chủ cho game đang phát hành.");
    Same(Throws<ArgumentOutOfRangeException>(() => q.GetChannel("BANK").Process(q.GetCharacter("G003-S01", "P001"), 0)),
        "Số tiền nạp phải lớn hơn 0.");
    return $"phí {bank.Fee:N0}; {card.Note}";
});

// Từ đây chạy nối tiếp trên một bộ dữ liệu mẫu mới, đúng thứ tự các ca của báo cáo Stage 04.
p = SampleData.CreatePublisher();

Case("TC-01", "Thêm người chơi trùng mã", () =>
    Same2(Throws<DuplicateIdException>(() => p.Players.Add(new Player("p001", "Người Trùng", new DateTime(2000, 1, 1), "0900000001"))),
        "Người chơi có mã 'P001' đã tồn tại."));

Case("TC-02", "Tìm mã không tồn tại", () =>
{
    Same(Throws<NotFoundException>(() => p.Players.Get("P999")), "Không tìm thấy người chơi có mã 'P999'.");
    Same(Throws<NotFoundException>(() => p.GetServer("G009-S01")), "Không tìm thấy máy chủ có mã 'G009-S01'.");
    Expect(p.Players.Find("P999") == null, "Find phải trả về null");
    Expect(p.Players.Find(" p001 ") != null, "Find không phân biệt hoa thường, bỏ khoảng trắng");
    return "Không tìm thấy người chơi có mã 'P999'.";
});

Case("TC-03", "Lọc tài khoản bị khóa, sắp xếp bằng lambda", () =>
{
    string locked = string.Join(", ", p.Players.Where(x => x.IsLocked).Select(x => x.ToString()));
    Same(locked, "P006 - Đỗ Hoàng Long");
    p.Games.Sort(g => g.Revenue, true);
    Same(string.Join(",", p.Games.GetAll().Select(g => g.GameId)), "G001,G002,G003,G004");
    p.Games.Sort(g => g.Title);
    Same(p.Games.GetAll()[0].GameId, "G003");
    p.Games.Sort(g => g.GameId);
    p.Players.Sort(x => x.FullName.Split(' ').Last() + " " + x.FullName);
    string byName = string.Join(",", p.Players.GetAll().Select(x => x.PlayerId));
    p.Players.Sort(x => x.PlayerId);
    Same(byName, "P004,P002,P003,P006,P005,P001");
    return locked + "; theo tên: " + byName;
});

Case("TC-04", "Lỗi nghiệp vụ là PublishingException", () =>
{
    try
    {
        p.CreateCharacter(p.Players.Get("P005"), p.GetServer("G001-S01"), "MaiKiem");
    }
    catch (PublishingException ex)
    {
        Expect(ex is BusinessRuleException, "phải là BusinessRuleException");
        return ex.Message;
    }
    throw new Exception("không ném lỗi");
});

Case("TC-05", "Doanh thu theo studio", () =>
{
    string rows = Rows(StatisticsReport.RevenueByStudio(p));
    Same(rows, "Thiên Long Studio | 2 | 3.284.280.000 | 1.127.062.000 ; Hanbit Games | 1 | 1.505.117.000 | 500.000.000 ; Sao Việt Interactive | 1 | 0 | 0");
    return rows;
});

Case("TC-06", "Doanh thu theo thể loại", () =>
{
    string rows = Rows(StatisticsReport.RevenueByGenre(p));
    Same(rows, "Nhập vai | 1 | 2.423.540.000 | 50,6% ; Chiến thuật | 1 | 1.505.117.000 | 31,4% ; Bắn súng | 1 | 860.740.000 | 18,0% ; Thẻ bài | 1 | 0 | 0,0%");
    return rows;
});

Case("TC-07", "Top 3 người chơi", () =>
{
    string rows = string.Join(" ; ", StatisticsReport.TopPlayers(p, 3).Rows.Select(r => r[0] + " " + r[4]));
    Same(rows, "P004 60.000.000 ; P001 27.000.000 ; P002 3.500.000");
    return rows;
});

Case("TC-08", "Hạng VIP", () =>
{
    string rows = Rows(StatisticsReport.VipTiers(p));
    Same(rows, "Kim cương | 1 | 16,7% ; Vàng | 1 | 16,7% ; Bạc | 0 | 0,0% ; Đồng | 1 | 16,7% ; Thường | 3 | 50,0%");
    return rows;
});

Case("TC-09", "Kênh thanh toán", () =>
{
    string rows = Rows(StatisticsReport.ChannelStats(p));
    Same(rows, "Chuyển khoản ngân hàng | 2 | 0 | 80.000.000 | 880.000 | 1,1% ; Ví điện tử | 3 | 0 | 8.100.000 | 243.000 | 3,0% ; Chợ ứng dụng | 1 | 0 | 2.000.000 | 600.000 | 30,0% ; Thẻ cào | 3 | 0 | 1.200.000 | 180.000 | 15,0%");
    return rows;
});

Case("TC-10", "Phân bố mệnh giá nạp", () =>
{
    string rows = string.Join(" ; ", StatisticsReport.TopUpDistribution(p).Rows.Select(r => $"{r[0]}: {r[1]} ({r[2]}) {r[3]}"));
    Same(rows, "Dưới 500.000: 2 (22%) ██ ; 500.000 đến dưới 5 triệu: 4 (44%) ████ ; 5 đến dưới 20 triệu: 1 (11%) █ ; Từ 20 triệu: 2 (22%) ██");
    return rows;
});

Case("TC-11", "Máy chủ theo game", () =>
{
    string rows = Rows(StatisticsReport.ServerStats(p));
    Same(rows, "G001 - Kiếm Vũ Giang Hồ | 3 | 6 | 24.000.000 ; G002 - Đại Chiến Tam Quốc | 1 | 3 | 5.300.000 ; G003 - Biệt Đội Thép | 1 | 2 | 62.000.000 ; G004 - Vương Quốc Thẻ Bài | 0 | 0 | 0");
    return rows;
});

Case("TC-12", "Người chơi dưới 18 tuổi", () =>
{
    string rows = string.Join(" ; ", StatisticsReport.MinorTopUp(p).Rows.Select(r => $"{r[0]} {r[3]} còn {r[4]}"));
    Same(rows, "P003 700.000 còn 300.000 ; P005 100.000 còn 900.000");
    return rows;
});

Case("TC-13", "Lưu toàn bộ", () =>
{
    ExcelStorage.Save(p, dataFile);
    using var wb = new XLWorkbook(dataFile);
    string sheets = string.Join(",", wb.Worksheets.Select(w => w.Name));
    Same(sheets, "Config,Studio,Player,Contract,Game,Server,Character,Transaction");
    Same(wb.Worksheet("Studio").Cell("F2").GetString(), "0281234501");
    Same(wb.Worksheet("Player").Cell("D2").GetString(), "0912345001");
    Expect(wb.Worksheet("Server").Cell("F2").IsEmpty(), "MergedInto phải trống");
    Expect(wb.Worksheet("Game").Cell("H5").IsEmpty(), "game chờ cấp phép để trống ngày phát hành");
    return sheets;
});

Case("TC-14", "Nạp lại, số liệu và bộ đếm giữ nguyên", () =>
{
    string before = Rows(StatisticsReport.TopPlayers(p, 3)) + Rows(StatisticsReport.RevenueByGame(p))
                    + Rows(StatisticsReport.ChannelStats(p)) + Rows(StatisticsReport.ServerStats(p));
    Publisher loaded = ExcelStorage.Load(dataFile);
    p = loaded;
    string after = Rows(StatisticsReport.TopPlayers(p, 3)) + Rows(StatisticsReport.RevenueByGame(p))
                   + Rows(StatisticsReport.ChannelStats(p)) + Rows(StatisticsReport.ServerStats(p));
    Same(after, before);
    string counts = $"{p.Studios.Count} studio, {p.Games.Count} game, {p.Players.Count} người chơi, {p.Servers.Count} máy chủ, "
                    + $"{p.Servers.Sum(s => s.Count)} nhân vật, {p.AllTransactions().Count} giao dịch";
    Same(counts, "3 studio, 4 game, 6 người chơi, 5 máy chủ, 11 nhân vật, 9 giao dịch");
    Expect(p.Players.Get("P006").IsLocked, "P006 phải còn bị khóa");
    Expect(p.Games.Get("G004").Status == GameStatus.Pending, "G004 phải còn chờ cấp phép");
    Same(p.Games.Get("G003").Contract.Describe(), "Ký ngày 01/03/2025. Studio nhận 35% doanh thu. Bảo đảm tối thiểu 400.000.000 đ.");
    Transaction tx = p.GetChannel("CARD").Process(p.GetCharacter("G001-S02", "P003"), 500_000m);
    Same(tx.TransactionId, "TX0010");
    Same(tx.Note, "Người chơi dưới 18 tuổi chỉ được nạp tối đa 1.000.000 đ mỗi tháng (đã nạp 700.000).");
    return counts + "; giao dịch mới " + tx.TransactionId + " bị từ chối";
});

Case("TC-15", "Lưu rồi nạp lại trạng thái đã đổi (gộp máy chủ, đóng game, giao dịch từ chối)", () =>
{
    p.GetServer("G001-S03").MergeInto(p.GetServer("G001-S02"));
    p.Games.Get("G003").CloseGame();
    ExcelStorage.Save(p, dataFile);
    Publisher loaded = ExcelStorage.Load(dataFile);
    Same(loaded.GetServer("G001-S03").MergedInto?.ServerId ?? "", "G001-S02");
    Expect(loaded.Games.Get("G003").Status == GameStatus.Closed && loaded.ServersOf(loaded.Games.Get("G003")).Count == 1,
        "game đã đóng vẫn phải còn máy chủ");
    Transaction rejected = loaded.AllTransactions().Last();
    Expect(rejected.TransactionId == "TX0010" && rejected.Status == TransactionStatus.Rejected, "TX0010 phải là Từ chối");
    Expect(loaded.GetCharacter("G001-S02", "P003").TotalTopUp == 500_000m, "giao dịch từ chối không cộng tổng nạp");
    Expect(Transaction.Counter == 10, "bộ đếm " + Transaction.Counter);
    p = SampleData.CreatePublisher();
    ExcelStorage.Save(p, dataFile);
    return "S03 gộp vào S02; G003 đã đóng còn 1 máy chủ; TX0010 Từ chối";
});

Case("TC-16", "Tạo file mẫu, nhập người chơi hai lần", () =>
{
    string template = ExcelStorage.CreatePlayerTemplate();
    var (ok1, errors1) = ExcelStorage.ImportPlayers(p, template);
    var (ok2, errors2) = ExcelStorage.ImportPlayers(p, template);
    Expect(ok1 == 1 && errors1.Count == 0, $"lần 1: {ok1} người, {errors1.Count} lỗi");
    Expect(ok2 == 0 && errors2.Count == 1, $"lần 2: {ok2} người, {errors2.Count} lỗi");
    Same(errors2[0], "Dòng 2: Người chơi có mã 'P099' đã tồn tại.");
    Same(p.Players.Get("P099").Phone, "0900000099");
    return "lần 1: 1 người chơi; lần 2: " + errors2[0];
});

Case("TC-17", "Nhập file có dòng sai số điện thoại", () =>
{
    string file = Path.Combine(work, "import.xlsx");
    File.Copy(ExcelStorage.TemplatePath, file);
    using (var wb = new XLWorkbook(file))
    {
        var ws = wb.Worksheet(1);
        ws.Cell("A2").Value = "P100";
        ws.Cell("A3").Value = "P101"; ws.Cell("B3").Value = "Sai Số"; ws.Cell("C3").Value = new DateTime(2001, 2, 3); ws.Cell("D3").Value = 12345;
        ws.Cell("A4").Value = "P102"; ws.Cell("B4").Value = "lê thị  hợp lệ"; ws.Cell("C4").Value = "05/06/2002"; ws.Cell("D4").Value = "0900000102";
        ws.Cell("A5").Value = "P103"; ws.Cell("B5").Value = "Sai Ngày"; ws.Cell("C5").Value = "hôm qua"; ws.Cell("D5").Value = "0900000103";
        wb.Save();
    }
    var (ok, errors) = ExcelStorage.ImportPlayers(p, file);
    Expect(ok == 2, $"{ok} người chơi");
    Same(string.Join(" ; ", errors), "Dòng 3: Số điện thoại phải gồm đúng 10 chữ số và bắt đầu bằng 0. ; Dòng 5: sai định dạng - 'hôm qua' không phải ngày dạng dd/MM/yyyy.");
    Same(p.Players.Get("P102").FullName + " " + p.Players.Get("P102").BirthDate.ToString("dd/MM/yyyy"), "Lê Thị Hợp Lệ 05/06/2002");
    return string.Join(" ; ", errors);
});

Case("TC-18", "Nạp nhầm file mẫu nhập người chơi", () =>
{
    Publisher before = p;
    string message = Throws<DataFileException>(() => { Publisher loaded = ExcelStorage.Load(ExcelStorage.TemplatePath); p = loaded; });
    Same(message, "File thiếu sheet 'Config'.");
    Expect(ReferenceEquals(p, before) && p.Players.Count == 9, "dữ liệu đang dùng phải giữ nguyên");
    return message;
});

Case("TC-19", "File dữ liệu bị sửa sai", () =>
{
    int counter = Transaction.Counter;
    string broken = Path.Combine(work, "broken.xlsx");
    File.Copy(dataFile, broken);
    EditCell(broken, "Game", "D2", 15);
    string age = Throws<DataFileException>(() => ExcelStorage.Load(broken));
    Same(age, "Sheet 'Game', dòng 2: Độ tuổi chỉ nhận 0, 12, 16 hoặc 18.");
    EditCell(broken, "Game", "D2", 16);
    EditCell(broken, "Character", "B2", "P777");
    string reference = Throws<DataFileException>(() => ExcelStorage.Load(broken));
    Same(reference, "Sheet 'Character', dòng 2: Không tìm thấy người chơi có mã 'P777'.");
    Expect(Transaction.Counter == counter, "nạp lỗi không được đổi bộ đếm mã giao dịch");
    Same(Throws<DataFileException>(() => ExcelStorage.Load(Path.Combine(work, "khong_co.xlsx"))), "Không tìm thấy file 'khong_co.xlsx'.");
    return age + " ; " + reference;
});

Case("TC-20", "Khôi phục dữ liệu mẫu", () =>
{
    p = SampleData.CreatePublisher();
    Expect(p.Players.Find("P099") == null && p.Players.Count == 6, "còn 6 người chơi");
    Transaction tx = p.GetChannel("WALLET").Process(p.GetCharacter("G001-S01", "P001"), 50_000m);
    Same(tx.TransactionId, "TX0010");
    return "6 người chơi; giao dịch mới " + tx.TransactionId;
});

Case("TC-21", "Xuất tất cả báo cáo và dữ liệu hiển thị", () =>
{
    string report = StatisticsReport.ExportAll(p);
    string data = StatisticsReport.ExportData(p);
    using var wb1 = new XLWorkbook(report);
    using var wb2 = new XLWorkbook(data);
    Expect(wb1.Worksheets.Count == 9, $"{wb1.Worksheets.Count} sheet báo cáo");
    Expect(wb2.Worksheets.Count == 8, $"{wb2.Worksheets.Count} sheet dữ liệu");
    Same(wb2.Worksheet("Studio").Cell("G4").GetString(), "0281234501");
    return $"{Path.GetFileName(report)}: 9 sheet; {Path.GetFileName(data)}: 8 sheet";
});

Console.WriteLine();
Console.WriteLine($"KET QUA: {passed} DAT, {failed} SAI");
return failed == 0 ? 0 : 1;

string Same2(string actual, string expected)
{
    if (actual != expected) throw new Exception($"nhận \"{actual}\", mong đợi \"{expected}\"");
    return actual;
}
