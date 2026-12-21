namespace GamePublishing.UI;

/// <summary>
/// Khung chung của các form nhập liệu: các dòng "nhãn + ô nhập", nút Lưu và Hủy.
/// Lớp con chỉ thêm ô nhập và viết Save(). Save() ném lỗi thì form vẫn mở để sửa.
/// </summary>
public abstract class EntryForm : Form
{
    private readonly TableLayoutPanel _fields = new()
    {
        Name = "fields", Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Padding = new Padding(12, 12, 12, 4)
    };

    private readonly FlowLayoutPanel _buttons = new()
    {
        Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(12, 4, 12, 12)
    };

    private readonly Button _btnSave = new() { Name = "btnSave", Text = "Lưu", AutoSize = true, MinimumSize = new Size(90, 30) };
    private readonly Button _btnCancel = new() { Name = "btnCancel", Text = "Hủy", AutoSize = true, MinimumSize = new Size(90, 30) };

    protected EntryForm(string title)
    {
        Text = title;
        Font = new Font("Segoe UI", 10F);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(480, 200);

        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _buttons.Controls.Add(_btnCancel);
        _buttons.Controls.Add(_btnSave);
        Controls.Add(_buttons);
        Controls.Add(_fields);

        AcceptButton = _btnSave;
        CancelButton = _btnCancel;
        _btnCancel.DialogResult = DialogResult.Cancel;
        _btnSave.Click += (s, e) =>
        {
            if (UiHelper.Run(Save)) DialogResult = DialogResult.OK;
        };
    }

    /// <summary>Số dòng nhập do lớp con quyết định, nên chiều cao form chỉ tính được khi đã thêm xong.</summary>
    protected override void OnLoad(EventArgs e)
    {
        PerformLayout();
        ClientSize = new Size(ClientSize.Width, _fields.Height + _buttons.Height);
        base.OnLoad(e);
    }

    /// <summary>Đọc các ô nhập và thực hiện thao tác; dữ liệu sai thì ném ngoại lệ.</summary>
    protected abstract void Save();

    protected T AddField<T>(string label, T control) where T : Control
    {
        control.Dock = DockStyle.Fill;
        control.Margin = new Padding(3, 4, 3, 4);
        int row = _fields.RowCount++;
        _fields.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 12, 4) }, 0, row);
        _fields.Controls.Add(control, 1, row);
        return control;
    }

    protected static TextBox NewText(string name, string text = "") => new() { Name = name, Text = text };

    protected static ComboBox NewCombo(string name) => new() { Name = name, DropDownStyle = ComboBoxStyle.DropDownList };

    protected static DateTimePicker NewDate(string name, DateTime value) => new()
    {
        Name = name, Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Value = value
    };
}
