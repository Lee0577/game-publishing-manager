using System.Globalization;
using ClosedXML.Excel;
using GamePublishing.Models;
using GamePublishing.Models.Channels;
using GamePublishing.Models.Contracts;

namespace GamePublishing.Services;

/// <summary>
/// Lưu và nạp toàn bộ dữ liệu bằng một file Excel: mỗi loại đối tượng một sheet, dòng 1 là tên cột,
/// tham chiếu giữa các đối tượng lưu bằng mã.
/// </summary>
public static class ExcelStorage
{
    private const string TYPE_SHARE = "RevenueShare";
    private const string TYPE_FIXED = "FixedFee";
    private const string TYPE_GUARANTEE = "MinimumGuarantee";

    public static string StorageFolder => Path.Combine(AppContext.BaseDirectory, "Storage");

    public static string DefaultPath => Path.Combine(StorageFolder, "GamePublishing.xlsx");

    public static string TemplatePath => Path.Combine(StorageFolder, "PlayerImportTemplate.xlsx");

    /// <summary>Ném IOException nếu file đang được mở bởi chương trình khác.</summary>
    public static void Save(Publisher publisher, string path)
    {
        using var wb = new XLWorkbook();

        var config = NewSheet(wb, "Config", "Key", "Value");
        WriteRow(config, 2, "PublisherName", publisher.Name);
        WriteRow(config, 3, "TransactionCounter", Transaction.Counter);

        var studios = NewSheet(wb, "Studio", "StudioId", "Name", "Country", "ContactName", "Email", "Phone");
        int row = 2;
        foreach (Studio s in publisher.Studios.GetAll())
            WriteRow(studios, row++, s.StudioId, s.Name, s.Country, s.ContactName, s.Email, s.Phone);

        var players = NewSheet(wb, "Player", "PlayerId", "FullName", "BirthDate", "Phone", "Locked");
        row = 2;
        foreach (Player p in publisher.Players.GetAll())
            WriteRow(players, row++, p.PlayerId, p.FullName, p.BirthDate, p.Phone, p.IsLocked ? 1 : 0);

        var contracts = NewSheet(wb, "Contract",
            "ContractId", "GameId", "Type", "SignDate", "SharePercent", "LicenseFee", "Guarantee");
        var games = NewSheet(wb, "Game",
            "GameId", "Title", "Genre", "AgeRating", "StudioId", "Status", "LicenseNo", "ReleaseDate", "Revenue");
        row = 2;
        foreach (Game g in publisher.Games.GetAll())
        {
            // MinimumGuaranteeContract là lớp con của RevenueShareContract nên phải xét trước.
            switch (g.Contract)
            {
                case MinimumGuaranteeContract m:
                    WriteRow(contracts, row, m.ContractId, g.GameId, TYPE_GUARANTEE, m.SignDate, m.SharePercent, null, m.Guarantee);
                    break;
                case RevenueShareContract s:
                    WriteRow(contracts, row, s.ContractId, g.GameId, TYPE_SHARE, s.SignDate, s.SharePercent, null, null);
                    break;
                case FixedFeeContract f:
                    WriteRow(contracts, row, f.ContractId, g.GameId, TYPE_FIXED, f.SignDate, null, f.LicenseFee, null);
                    break;
            }
            WriteRow(games, row, g.GameId, g.Title, g.Genre.ToString(), g.AgeRating, g.Studio.StudioId,
                g.Status.ToString(), g.LicenseNo,
                g.Status == GameStatus.Pending ? null : g.ReleaseDate, g.Revenue);
            row++;
        }

        var servers = NewSheet(wb, "Server", "ServerId", "Name", "GameId", "OpenDate", "Capacity", "MergedInto");
        var characters = NewSheet(wb, "Character", "ServerId", "PlayerId", "Nickname", "CreatedAt");
        row = 2;
        int characterRow = 2;
        foreach (Server s in publisher.Servers)
        {
            WriteRow(servers, row++, s.ServerId, s.Name, s.Game.GameId, s.OpenDate, s.Capacity,
                s.MergedInto?.ServerId ?? "");
            foreach (Character c in s.Characters)
                WriteRow(characters, characterRow++, s.ServerId, c.Player.PlayerId, c.Nickname, c.CreatedAt);
        }

        var transactions = NewSheet(wb, "Transaction",
            "TransactionId", "ChannelId", "ServerId", "PlayerId", "Amount", "Time", "Fee", "Status", "Note");
        row = 2;
        foreach (Transaction t in publisher.AllTransactions())
            WriteRow(transactions, row++, t.TransactionId, t.ChannelId, t.Character.Server.ServerId,
                t.Character.Player.PlayerId, t.Amount, t.Time, t.Fee, t.Status.ToString(), t.Note);

        foreach (var sheet in wb.Worksheets) sheet.Columns().AdjustToContents();
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        wb.SaveAs(path);
    }

    /// <summary>
    /// Dựng một Publisher mới từ file theo thứ tự phụ thuộc: đối tượng được tham chiếu có trước
    /// đối tượng tham chiếu tới nó. Mọi lỗi được báo bằng DataFileException; Publisher đang dùng
    /// không bị đụng tới.
    /// </summary>
    public static Publisher Load(string path)
    {
        if (!File.Exists(path))
            throw new DataFileException($"Không tìm thấy file '{Path.GetFileName(path)}'.");

        XLWorkbook wb;
        try
        {
            wb = new XLWorkbook(path);
        }
        catch (Exception ex)
        {
            throw new DataFileException($"Không đọc được file '{Path.GetFileName(path)}': {ex.Message}", ex);
        }

        using (wb)
        {
            try
            {
                return Build(wb);
            }
            catch (Exception ex) when (ex is not DataFileException)
            {
                throw new DataFileException(ex.Message, ex);
            }
        }
    }

    /// <summary>
    /// Thêm người chơi từ file Excel. Dòng lỗi được bỏ qua và ghi lại lý do, các dòng khác vẫn được thêm.
    /// </summary>
    public static (int ok, List<string> errors) ImportPlayers(Publisher publisher, string path)
    {
        if (!File.Exists(path))
            throw new DataFileException($"Không tìm thấy file '{Path.GetFileName(path)}'.");

        int ok = 0;
        var errors = new List<string>();
        using var wb = new XLWorkbook(path);
        var ws = wb.Worksheets.First();
        foreach (var row in ws.RangeUsed()?.RowsUsed().Skip(1) ?? Enumerable.Empty<IXLRangeRow>())
        {
            try { publisher.Players.Add(ReadPlayer(row)); ok++; }
            catch (ArgumentException ex) { errors.Add($"Dòng {row.RowNumber()}: {ex.Message}"); }
            catch (DuplicateIdException ex) { errors.Add($"Dòng {row.RowNumber()}: {ex.Message}"); }
            catch (FormatException ex) { errors.Add($"Dòng {row.RowNumber()}: sai định dạng - {ex.Message}"); }
        }
        return (ok, errors);
    }

    public static string CreatePlayerTemplate()
    {
        using var wb = new XLWorkbook();
        var ws = NewSheet(wb, "Player", "PlayerId", "FullName", "BirthDate", "Phone");
        WriteRow(ws, 2, "P099", "Nguyễn Văn Mẫu", new DateTime(2000, 1, 1), "0900000099");
        ws.Columns().AdjustToContents();
        Directory.CreateDirectory(StorageFolder);
        wb.SaveAs(TemplatePath);
        return TemplatePath;
    }

    private static Publisher Build(XLWorkbook wb)
    {
        var config = new Dictionary<string, string>();
        ForEachRow(wb, "Config", row => config[ReadText(row, 1)] = ReadText(row, 2));
        if (!config.TryGetValue("PublisherName", out string? name)
            || !config.TryGetValue("TransactionCounter", out string? counterText)
            || !int.TryParse(counterText, out int counter))
            throw new DataFileException("Sheet 'Config' thiếu PublisherName hoặc TransactionCounter.");
        var publisher = new Publisher(name);

        ForEachRow(wb, "Studio", row => publisher.Studios.Add(new Studio(
            ReadText(row, 1), ReadText(row, 2), ReadText(row, 3), ReadText(row, 4), ReadText(row, 5), ReadText(row, 6))));

        ForEachRow(wb, "Player", row =>
        {
            Player player = ReadPlayer(row);
            if (ReadText(row, 5) == "1") player.Lock();
            publisher.Players.Add(player);
        });

        var contracts = new Dictionary<string, Contract>(StringComparer.OrdinalIgnoreCase);
        ForEachRow(wb, "Contract", row =>
        {
            string id = ReadText(row, 1);
            DateTime signDate = RequireDate(row, 4);
            string type = ReadText(row, 3);
            contracts[ReadText(row, 2)] = type switch
            {
                TYPE_SHARE => new RevenueShareContract(id, signDate, (double)ReadDecimal(row, 5)),
                TYPE_FIXED => new FixedFeeContract(id, signDate, ReadDecimal(row, 6)),
                TYPE_GUARANTEE => new MinimumGuaranteeContract(id, signDate, (double)ReadDecimal(row, 5), ReadDecimal(row, 7)),
                _ => throw new FormatException($"Loại hợp đồng '{type}' không hợp lệ.")
            };
        });

        ForEachRow(wb, "Game", row =>
        {
            string id = ReadText(row, 1);
            if (!contracts.TryGetValue(id, out Contract? contract))
                throw new FormatException($"Game '{id}' không có hợp đồng trong sheet 'Contract'.");
            var game = new Game(id, ReadText(row, 2), ReadEnum<Genre>(row, 3), (int)ReadDecimal(row, 4),
                publisher.Studios.Get(ReadText(row, 5)), contract);
            game.Restore(ReadEnum<GameStatus>(row, 6), ReadText(row, 7), ReadDate(row, 8) ?? default, ReadDecimal(row, 9));
            publisher.Games.Add(game);
        });

        // Máy chủ đích có thể nằm ở dòng sau, nên đọc hết sheet rồi mới nối quan hệ gộp.
        var merges = new List<(Server server, string targetId)>();
        ForEachRow(wb, "Server", row =>
        {
            Server server = publisher.RestoreServer(ReadText(row, 1), ReadText(row, 2),
                publisher.Games.Get(ReadText(row, 3)), RequireDate(row, 4), (int)ReadDecimal(row, 5));
            string targetId = ReadText(row, 6);
            if (targetId != "") merges.Add((server, targetId));
        });
        foreach (var (server, targetId) in merges)
            server.MergeInto(publisher.GetServer(targetId));

        ForEachRow(wb, "Character", row =>
            publisher.GetServer(ReadText(row, 1)).RestoreCharacter(
                publisher.Players.Get(ReadText(row, 2)), ReadText(row, 3), RequireDate(row, 4)));

        ForEachRow(wb, "Transaction", row =>
            publisher.GetChannel(ReadText(row, 2)).RestoreTransaction(
                ReadText(row, 1), publisher.GetCharacter(ReadText(row, 3), ReadText(row, 4)),
                ReadDecimal(row, 5), RequireDate(row, 6), ReadDecimal(row, 7),
                ReadEnum<TransactionStatus>(row, 8), ReadText(row, 9)));

        // Đặt bộ đếm ở bước cuối: nạp lỗi giữa chừng thì bộ đếm đang dùng không đổi.
        Transaction.SyncCounter(counter);
        return publisher;
    }

    private static IXLWorksheet NewSheet(XLWorkbook wb, string name, params string[] headers)
    {
        var ws = wb.Worksheets.Add(name);
        for (int c = 0; c < headers.Length; c++) ws.Cell(1, c + 1).Value = headers[c];
        ws.Row(1).Style.Font.Bold = true;
        return ws;
    }

    /// <summary>Ghi đúng kiểu số, ngày, chuỗi; mã và số điện thoại là chuỗi nên giữ được số 0 đầu.</summary>
    private static void WriteRow(IXLWorksheet ws, int row, params object?[] values)
    {
        for (int c = 0; c < values.Length; c++)
        {
            var cell = ws.Cell(row, c + 1);
            switch (values[c])
            {
                case null: break;
                case string text: cell.Value = text; break;
                case int number: cell.Value = number; break;
                case double number: cell.Value = number; break;
                case decimal number: cell.Value = number; break;
                case DateTime time:
                    cell.Value = time;
                    cell.Style.DateFormat.Format = time.TimeOfDay == TimeSpan.Zero ? "dd/MM/yyyy" : "dd/MM/yyyy HH:mm:ss";
                    break;
                default: cell.Value = values[c]!.ToString(); break;
            }
        }
    }

    private static IXLWorksheet GetSheet(XLWorkbook wb, string name) =>
        wb.Worksheets.TryGetWorksheet(name, out IXLWorksheet? ws)
            ? ws
            : throw new DataFileException($"File thiếu sheet '{name}'.");

    /// <summary>Duyệt các dòng dữ liệu của một sheet; lỗi của dòng nào được bọc kèm tên sheet và số dòng.</summary>
    private static void ForEachRow(XLWorkbook wb, string sheetName, Action<IXLRangeRow> handle)
    {
        foreach (var row in GetSheet(wb, sheetName).RangeUsed()?.RowsUsed().Skip(1)
                            ?? Enumerable.Empty<IXLRangeRow>())
        {
            try { handle(row); }
            catch (Exception ex) when (ex is not DataFileException)
            {
                throw new DataFileException(
                    $"Sheet '{sheetName}', dòng {row.RowNumber()}: {ex.Message}", ex);
            }
        }
    }

    private static Player ReadPlayer(IXLRangeRow row) =>
        new(ReadText(row, 1), ReadText(row, 2), RequireDate(row, 3), ReadText(row, 4));

    private static string ReadText(IXLRangeRow row, int column) => row.Cell(column).GetString().Trim();

    private static DateTime? ReadDate(IXLRangeRow row, int column)
    {
        var cell = row.Cell(column);
        if (cell.Value.IsDateTime) return cell.Value.GetDateTime();
        string text = cell.GetString().Trim();
        if (text == "") return null;
        if (DateTime.TryParseExact(text, new[] { "dd/MM/yyyy", "d/M/yyyy", "dd/MM/yyyy HH:mm:ss" },
                CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
            return date;
        throw new FormatException($"'{text}' không phải ngày dạng dd/MM/yyyy.");
    }

    private static DateTime RequireDate(IXLRangeRow row, int column) =>
        ReadDate(row, column) ?? throw new FormatException($"cột {column} thiếu ngày.");

    private static decimal ReadDecimal(IXLRangeRow row, int column)
    {
        var cell = row.Cell(column);
        if (cell.Value.IsNumber) return (decimal)cell.Value.GetNumber();
        string text = cell.GetString().Trim();
        if (text == "") return 0;
        if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal number))
            return number;
        throw new FormatException($"'{text}' không phải số.");
    }

    private static T ReadEnum<T>(IXLRangeRow row, int column) where T : struct, Enum
    {
        string text = ReadText(row, column);
        if (Enum.TryParse(text, out T value) && Enum.IsDefined(value)) return value;
        throw new FormatException($"'{text}' không phải giá trị {typeof(T).Name} hợp lệ.");
    }
}
