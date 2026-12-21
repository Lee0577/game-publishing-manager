using GamePublishing.Models;
using GamePublishing.Services;

namespace GamePublishing.UI;

/// <summary>Mở máy chủ mới, hoặc sửa tên và sức chứa của máy chủ có sẵn.</summary>
public class ServerForm : EntryForm
{
    private readonly Publisher _publisher;
    private readonly Server? _editing;
    private readonly TextBox txtId, txtName, txtCapacity;
    private readonly ComboBox cboGame;
    private readonly DateTimePicker dtpOpen;

    public ServerForm(Publisher publisher, Server? editing = null) : base(editing == null ? "Mở máy chủ" : "Sửa máy chủ")
    {
        _publisher = publisher;
        _editing = editing;
        txtId = AddField("Mã máy chủ", NewText("txtId", editing?.ServerId ?? ""));
        txtName = AddField("Tên máy chủ", NewText("txtName", editing?.Name ?? ""));
        cboGame = AddField("Game", NewCombo("cboGame"));
        dtpOpen = AddField("Ngày mở", NewDate("dtpOpen", editing?.OpenDate ?? DateTime.Today));
        txtCapacity = AddField("Sức chứa", NewText("txtCapacity", (editing?.Capacity ?? 1000).ToString()));

        UiHelper.FillCombo(cboGame, publisher.Games.GetAll());
        if (editing != null)
        {
            cboGame.SelectedItem = editing.Game;
            txtId.Enabled = cboGame.Enabled = dtpOpen.Enabled = false;
        }
    }

    protected override void Save()
    {
        int capacity = (int)UiHelper.ParseMoney(txtCapacity.Text, "Sức chứa");
        if (_editing == null)
        {
            _publisher.OpenServer(txtId.Text, txtName.Text, UiHelper.Selected<Game>(cboGame, "game"), dtpOpen.Value, capacity);
            return;
        }
        if (string.IsNullOrWhiteSpace(txtName.Text))
            throw new ArgumentException("Tên máy chủ không được để trống.");
        _editing.Capacity = capacity;
        _editing.Name = txtName.Text;
    }
}
