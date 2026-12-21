using GamePublishing.Models;
using GamePublishing.Services;

namespace GamePublishing.UI;

public class PlayerForm : EntryForm
{
    private readonly Publisher _publisher;
    private readonly Player? _editing;
    private readonly TextBox txtId, txtName, txtPhone;
    private readonly DateTimePicker dtpBirth;

    public PlayerForm(Publisher publisher, Player? editing = null) : base(editing == null ? "Thêm người chơi" : "Sửa người chơi")
    {
        _publisher = publisher;
        _editing = editing;
        txtId = AddField("Mã người chơi", NewText("txtId", editing?.PlayerId ?? ""));
        txtName = AddField("Họ tên", NewText("txtName", editing?.FullName ?? ""));
        dtpBirth = AddField("Ngày sinh", NewDate("dtpBirth", editing?.BirthDate ?? new DateTime(2000, 1, 1)));
        txtPhone = AddField("Số điện thoại", NewText("txtPhone", editing?.Phone ?? ""));
        txtId.Enabled = editing == null;
    }

    protected override void Save()
    {
        var input = new Player(_editing?.PlayerId ?? txtId.Text, txtName.Text, dtpBirth.Value, txtPhone.Text);
        if (_editing == null)
        {
            _publisher.Players.Add(input);
            return;
        }
        _editing.FullName = input.FullName;
        _editing.BirthDate = input.BirthDate;
        _editing.Phone = input.Phone;
    }
}
