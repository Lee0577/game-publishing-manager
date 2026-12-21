namespace GamePublishing.Models.Channels;

public class AppStoreChannel : PaymentChannel
{
    public const double FEE_RATE = 30;

    public override string FeeRule => $"{FEE_RATE:0.##}%";

    public AppStoreChannel() : base("STORE", "Chợ ứng dụng") { }

    protected override decimal CalculateFee(decimal amount) => Percent(amount, FEE_RATE);
}
