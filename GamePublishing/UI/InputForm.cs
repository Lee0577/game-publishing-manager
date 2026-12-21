namespace GamePublishing.UI;

/// <summary>Hộp nhập nhanh vài giá trị cho một thao tác (phát hành game, đổi tỷ lệ chia, gộp máy chủ).</summary>
public class InputForm : EntryForm
{
    /// <summary>Thao tác chạy khi bấm Lưu; ném lỗi thì hộp nhập vẫn mở.</summary>
    public Action OnSave { get; set; } = () => { };

    public InputForm(string title) : base(title) { }

    public T Add<T>(string label, T control) where T : Control => AddField(label, control);

    public TextBox AddText(string label, string name, string text = "") => AddField(label, NewText(name, text));

    public ComboBox AddCombo(string label, string name) => AddField(label, NewCombo(name));

    public DateTimePicker AddDate(string label, string name, DateTime value) => AddField(label, NewDate(name, value));

    protected override void Save() => OnSave();
}
