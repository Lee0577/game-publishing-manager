using GamePublishing.Models;
using GamePublishing.Models.Channels;
using GamePublishing.Services;

namespace GamePublishing.UI;

/// <summary>Nạp tiền cho một nhân vật qua một kênh. Giao dịch bị từ chối vẫn là một kết quả hợp lệ.</summary>
public class TopUpForm : EntryForm
{
    private readonly ComboBox cboChannel, cboCharacter;
    private readonly TextBox txtAmount;

    /// <summary>Giao dịch vừa tạo; null nếu người dùng hủy.</summary>
    public Transaction? Result { get; private set; }

    public TopUpForm(Publisher publisher, PaymentChannel? channel = null) : base("Nạp tiền cho nhân vật")
    {
        cboChannel = AddField("Kênh thanh toán", NewCombo("cboChannel"));
        cboCharacter = AddField("Nhân vật", NewCombo("cboCharacter"));
        txtAmount = AddField("Số tiền (đ)", NewText("txtAmount"));
        UiHelper.FillCombo(cboChannel, publisher.Channels);
        UiHelper.FillCombo(cboCharacter, publisher.Servers.SelectMany(s => s.Characters));
        if (channel != null) cboChannel.SelectedItem = channel;
    }

    protected override void Save() =>
        Result = UiHelper.Selected<PaymentChannel>(cboChannel, "kênh thanh toán").Process(
            UiHelper.Selected<Character>(cboCharacter, "nhân vật"), UiHelper.ParseMoney(txtAmount.Text, "Số tiền"));
}
