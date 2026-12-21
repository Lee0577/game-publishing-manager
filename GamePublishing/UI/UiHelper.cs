using System.Globalization;
using GamePublishing.Models;
using GamePublishing.Utils;

namespace GamePublishing.UI;

/// <summary>Một lựa chọn enum trong ComboBox: giữ giá trị, hiện tên tiếng Việt.</summary>
public record EnumOption<T>(T Value, string Text) where T : struct, Enum
{
    public override string ToString() => Text;
}

/// <summary>Phần dùng chung của mọi form: chạy thao tác có bắt lỗi, hộp thoại, đổ dữ liệu vào lưới và ComboBox.</summary>
public static class UiHelper
{
    public const string AppTitle = "Quản lý phát hành game";

    /// <summary>Mọi hộp thoại đi qua delegate này, nên chương trình kiểm thử giao diện thay được bằng hàm ghi nhận.</summary>
    public static Func<string, MessageBoxButtons, MessageBoxIcon, DialogResult> ShowBox =
        (text, buttons, icon) => MessageBox.Show(text, AppTitle, buttons, icon);

    /// <summary>
    /// Chạy một thao tác và báo lỗi bằng hộp thoại. Lớp ngoại lệ con phải đứng trước lớp cha
    /// PublishingException, nếu không trình biên dịch báo CS0160.
    /// </summary>
    public static bool Run(Action action)
    {
        try { action(); return true; }
        catch (NotFoundException ex)    { Error(ex.Message); }
        catch (DuplicateIdException ex) { Error(ex.Message + " Vui lòng dùng mã khác."); }
        catch (DataFileException ex)    { Error("Lỗi dữ liệu file: " + ex.Message); }
        catch (PublishingException ex)  { Error(ex.Message); }
        catch (ArgumentException ex)    { Error("Dữ liệu không hợp lệ: " + ex.Message); }
        catch (IOException ex)
            { Error("Lỗi đọc/ghi file (file đang mở?): " + ex.Message); }
        return false;
    }

    public static void Error(string message) => ShowBox(message, MessageBoxButtons.OK, MessageBoxIcon.Error);

    public static void Info(string message) => ShowBox(message, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static bool Confirm(string message) =>
        ShowBox(message, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    public static DataGridView NewGrid(string name) => new()
    {
        Name = name,
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        MultiSelect = false,
        RowHeadersVisible = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells,
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
        BackgroundColor = SystemColors.Window,
        BorderStyle = BorderStyle.FixedSingle
    };

    public static void Fill<T>(DataGridView grid, string[] headers, IEnumerable<T> items) where T : ITableRow =>
        FillRows(grid, headers, items.Select(x => x.ToRow()));

    public static void Fill(DataGridView grid, SheetData data) => FillRows(grid, data.Headers, data.Rows);

    /// <summary>Ô của dòng đang chọn; cột 0 của mọi lưới là mã đối tượng.</summary>
    public static string SelectedCell(DataGridView grid, int column = 0)
    {
        if (grid.CurrentRow == null)
            throw new BusinessRuleException("Chưa chọn dòng nào trong bảng.");
        return grid.CurrentRow.Cells[column].Value?.ToString() ?? "";
    }

    public static void FillEnum<T>(ComboBox combo, string? allText = null) where T : struct, Enum
    {
        combo.Items.Clear();
        if (allText != null) combo.Items.Add(allText);
        foreach (T value in Enum.GetValues<T>())
            combo.Items.Add(new EnumOption<T>(value, EnumDisplay.Text(value)));
        combo.SelectedIndex = 0;
    }

    /// <summary>null khi đang chọn mục "Tất cả".</summary>
    public static T? SelectedEnum<T>(ComboBox combo) where T : struct, Enum =>
        combo.SelectedItem is EnumOption<T> option ? option.Value : null;

    public static void SelectEnum<T>(ComboBox combo, T value) where T : struct, Enum =>
        combo.SelectedItem = combo.Items.OfType<EnumOption<T>>().First(o => o.Value.Equals(value));

    /// <summary>Nạp danh sách đối tượng vào ComboBox; giữ lại mục đang chọn nếu nó còn trong danh sách.</summary>
    public static void FillCombo<T>(ComboBox combo, IEnumerable<T> items, string? allText = null) where T : class
    {
        object? selected = combo.SelectedItem;
        combo.Items.Clear();
        if (allText != null) combo.Items.Add(allText);
        foreach (T item in items) combo.Items.Add(item);
        if (selected != null && combo.Items.Contains(selected)) combo.SelectedItem = selected;
        else if (combo.Items.Count > 0) combo.SelectedIndex = 0;
    }

    public static T Selected<T>(ComboBox combo, string name) where T : class =>
        combo.SelectedItem as T ?? throw new ArgumentException($"Chưa chọn {name}.");

    public static decimal ParseMoney(string text, string name)
    {
        string digits = text.Replace(".", "").Replace(",", "").Replace(" ", "");
        if (decimal.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out decimal value))
            return value;
        throw new ArgumentException($"{name} phải là số nguyên.");
    }

    public static double ParsePercent(string text, string name)
    {
        if (double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
            return value;
        throw new ArgumentException($"{name} phải là số.");
    }

    private static void FillRows(DataGridView grid, string[] headers, IEnumerable<string[]> rows)
    {
        int current = grid.CurrentRow?.Index ?? 0;
        grid.SuspendLayout();
        grid.Rows.Clear();
        if (grid.Columns.Count != headers.Length
            || !headers.SequenceEqual(grid.Columns.Cast<DataGridViewColumn>().Select(c => c.HeaderText)))
        {
            grid.Columns.Clear();
            foreach (string header in headers)
                grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = header, SortMode = DataGridViewColumnSortMode.NotSortable });
            grid.Columns[^1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            grid.Columns[^1].MinimumWidth = 120;
        }
        foreach (string[] row in rows) grid.Rows.Add(row.Cast<object>().ToArray());
        if (grid.Rows.Count > 0)
            grid.CurrentCell = grid.Rows[Math.Min(current, grid.Rows.Count - 1)].Cells[0];
        grid.ResumeLayout();
    }
}
