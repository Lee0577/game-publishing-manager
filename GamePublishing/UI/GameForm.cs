using GamePublishing.Models;
using GamePublishing.Models.Contracts;
using GamePublishing.Services;

namespace GamePublishing.UI;

/// <summary>Thêm game kèm hợp đồng, hoặc sửa tên, thể loại, độ tuổi của game có sẵn.</summary>
public class GameForm : EntryForm
{
    private static readonly string[] ContractTypes = { "Chia doanh thu", "Phí cố định", "Bảo đảm tối thiểu" };

    private readonly Publisher _publisher;
    private readonly Game? _editing;

    private readonly TextBox txtId, txtTitle, txtContractId, txtShare, txtFee, txtGuarantee;
    private readonly ComboBox cboGenre, cboAge, cboStudio, cboContractType;
    private readonly DateTimePicker dtpSign;

    public GameForm(Publisher publisher, Game? editing = null) : base(editing == null ? "Thêm game" : "Sửa game")
    {
        _publisher = publisher;
        _editing = editing;

        txtId = AddField("Mã game", NewText("txtId", editing?.GameId ?? ""));
        txtTitle = AddField("Tên game", NewText("txtTitle", editing?.Title ?? ""));
        cboGenre = AddField("Thể loại", NewCombo("cboGenre"));
        cboAge = AddField("Độ tuổi", NewCombo("cboAge"));
        cboStudio = AddField("Studio", NewCombo("cboStudio"));
        cboContractType = AddField("Loại hợp đồng", NewCombo("cboContractType"));
        txtContractId = AddField("Mã hợp đồng", NewText("txtContractId"));
        dtpSign = AddField("Ngày ký", NewDate("dtpSign", DateTime.Today));
        txtShare = AddField("Tỷ lệ chia (%)", NewText("txtShare", "30"));
        txtFee = AddField("Phí bản quyền", NewText("txtFee"));
        txtGuarantee = AddField("Mức bảo đảm", NewText("txtGuarantee"));

        UiHelper.FillEnum<Genre>(cboGenre);
        foreach (int age in Game.AGE_RATINGS) cboAge.Items.Add(age);
        cboAge.SelectedIndex = 0;
        UiHelper.FillCombo(cboStudio, publisher.Studios.GetAll());
        cboContractType.Items.AddRange(ContractTypes);
        cboContractType.SelectedIndexChanged += (s, e) => ShowContractFields();
        cboContractType.SelectedIndex = 0;

        if (editing != null)
        {
            UiHelper.SelectEnum(cboGenre, editing.Genre);
            cboAge.SelectedItem = editing.AgeRating;
            cboStudio.SelectedItem = editing.Studio;
            Control[] locked = { txtId, cboStudio, cboContractType, txtContractId, dtpSign, txtShare, txtFee, txtGuarantee };
            foreach (Control control in locked) control.Enabled = false;
        }
    }

    protected override void Save()
    {
        Genre genre = UiHelper.SelectedEnum<Genre>(cboGenre) ?? throw new ArgumentException("Chưa chọn thể loại.");
        int ageRating = (int)cboAge.SelectedItem!;
        if (_editing != null)
        {
            // Dựng thử một game tạm để kiểm tra hết dữ liệu trước khi sửa game thật.
            _ = new Game(_editing.GameId, txtTitle.Text, genre, ageRating, _editing.Studio, _editing.Contract);
            _editing.Title = txtTitle.Text;
            _editing.Genre = genre;
            _editing.AgeRating = ageRating;
            return;
        }

        Contract contract = cboContractType.SelectedIndex switch
        {
            0 => new RevenueShareContract(txtContractId.Text, dtpSign.Value, UiHelper.ParsePercent(txtShare.Text, "Tỷ lệ chia")),
            1 => new FixedFeeContract(txtContractId.Text, dtpSign.Value, UiHelper.ParseMoney(txtFee.Text, "Phí bản quyền")),
            _ => new MinimumGuaranteeContract(txtContractId.Text, dtpSign.Value,
                UiHelper.ParsePercent(txtShare.Text, "Tỷ lệ chia"), UiHelper.ParseMoney(txtGuarantee.Text, "Mức bảo đảm"))
        };
        Studio studio = UiHelper.Selected<Studio>(cboStudio, "studio");
        _publisher.Games.Add(new Game(txtId.Text, txtTitle.Text, genre, ageRating, studio, contract));
    }

    private void ShowContractFields()
    {
        if (_editing != null) return;
        txtShare.Enabled = cboContractType.SelectedIndex != 1;
        txtFee.Enabled = cboContractType.SelectedIndex == 1;
        txtGuarantee.Enabled = cboContractType.SelectedIndex == 2;
    }
}
