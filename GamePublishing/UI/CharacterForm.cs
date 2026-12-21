using GamePublishing.Models;
using GamePublishing.Services;

namespace GamePublishing.UI;

public class CharacterForm : EntryForm
{
    private readonly Publisher _publisher;
    private readonly ComboBox cboPlayer, cboServer;
    private readonly TextBox txtNickname;

    public CharacterForm(Publisher publisher, Server? server = null) : base("Tạo nhân vật")
    {
        _publisher = publisher;
        cboPlayer = AddField("Người chơi", NewCombo("cboPlayer"));
        cboServer = AddField("Máy chủ", NewCombo("cboServer"));
        txtNickname = AddField("Biệt danh", NewText("txtNickname"));
        UiHelper.FillCombo(cboPlayer, publisher.Players.GetAll());
        UiHelper.FillCombo(cboServer, publisher.Servers);
        if (server != null) cboServer.SelectedItem = server;
    }

    protected override void Save() =>
        _publisher.CreateCharacter(UiHelper.Selected<Player>(cboPlayer, "người chơi"),
            UiHelper.Selected<Server>(cboServer, "máy chủ"), txtNickname.Text);
}
