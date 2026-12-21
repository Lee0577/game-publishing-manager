using ClosedXML.Excel;

namespace GamePublishing.Utils;

/// <summary>Một bảng dữ liệu đã đổi sang chuỗi: hiện lên lưới hoặc ghi thành một sheet Excel.</summary>
public record SheetData(string SheetName, string Title, string[] Headers, List<string[]> Rows)
{
    public static SheetData From<T>(string sheetName, string title, string[] headers, IEnumerable<T> items)
        where T : ITableRow =>
        new(sheetName, title, headers, items.Select(x => x.ToRow()).ToList());
}

/// <summary>Ghi các bảng dữ liệu để xem ra file .xlsx bằng ClosedXML.</summary>
public static class ExcelExporter
{
    public static string OutputFolder => Path.Combine(AppContext.BaseDirectory, "Output");

    /// <summary>
    /// Ghi mỗi SheetData thành một sheet của OutputFolder/fileName và trả về đường dẫn.
    /// Dữ liệu ghi dạng chuỗi để giữ số 0 đầu của SĐT và mã số.
    /// Ném IOException nếu file đang được mở bởi chương trình khác.
    /// </summary>
    public static string ExportSheets(string fileName, params SheetData[] sheets)
    {
        Directory.CreateDirectory(OutputFolder);
        string path = Path.Combine(OutputFolder, fileName);

        using var workbook = new XLWorkbook();
        foreach (SheetData data in sheets)
        {
            var sheet = workbook.Worksheets.Add(data.SheetName);
            int columnCount = data.Headers.Length + 1;

            sheet.Cell(1, 1).Value = data.Title.ToUpper();
            sheet.Range(1, 1, 1, columnCount).Merge();
            sheet.Cell(1, 1).Style.Font.Bold = true;
            sheet.Cell(1, 1).Style.Font.FontSize = 14;
            sheet.Cell(1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            sheet.Cell(3, 1).Value = "STT";
            for (int c = 0; c < data.Headers.Length; c++) sheet.Cell(3, c + 2).Value = data.Headers[c];
            var headerRow = sheet.Range(3, 1, 3, columnCount);
            headerRow.Style.Font.Bold = true;
            headerRow.Style.Fill.BackgroundColor = XLColor.LightSteelBlue;
            headerRow.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            for (int r = 0; r < data.Rows.Count; r++)
            {
                sheet.Cell(r + 4, 1).Value = r + 1;
                for (int c = 0; c < data.Rows[r].Length; c++)
                    sheet.Cell(r + 4, c + 2).Value = data.Rows[r][c];
            }

            var tableRange = sheet.Range(3, 1, data.Rows.Count + 3, columnCount);
            tableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            tableRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            sheet.Columns().AdjustToContents();
        }
        workbook.SaveAs(path);
        return path;
    }
}
