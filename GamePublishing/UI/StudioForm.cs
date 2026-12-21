using GamePublishing.Models;
using GamePublishing.Services;

namespace GamePublishing.UI;

public class StudioForm : EntryForm
{
    private readonly Publisher _publisher;
    private readonly Studio? _editing;
    private readonly TextBox txtId, txtName, txtCountry, txtContact, txtEmail, txtPhone;

    public StudioForm(Publisher publisher, Studio? editing = null) : base(editing == null ? "Thêm studio" : "Sửa studio")
    {
        _publisher = publisher;
        _editing = editing;
        txtId = AddField("Mã studio", NewText("txtId", editing?.StudioId ?? ""));
        txtName = AddField("Tên studio", NewText("txtName", editing?.Name ?? ""));
        txtCountry = AddField("Quốc gia", NewText("txtCountry", editing?.Country ?? ""));
        txtContact = AddField("Người liên hệ", NewText("txtContact", editing?.ContactName ?? ""));
        txtEmail = AddField("Email", NewText("txtEmail", editing?.Email ?? ""));
        txtPhone = AddField("Số điện thoại", NewText("txtPhone", editing?.Phone ?? ""));
        txtId.Enabled = editing == null;
    }

    protected override void Save()
    {
        var input = new Studio(_editing?.StudioId ?? txtId.Text, txtName.Text, txtCountry.Text,
            txtContact.Text, txtEmail.Text, txtPhone.Text);
        if (_editing == null)
        {
            _publisher.Studios.Add(input);
            return;
        }
        _editing.Name = input.Name;
        _editing.Country = input.Country;
        _editing.ContactName = input.ContactName;
        _editing.Email = input.Email;
        _editing.Phone = input.Phone;
    }
}
