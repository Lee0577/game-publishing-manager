namespace GamePublishing.Models.Channels;

public class EWalletChannel : PaymentChannel
{
    public const double FEE_RATE = 3;
    public const decimal MIN = 10_000m;
    public const decimal MAX = 20_000_000m;

    public override string FeeRule => $"{FEE_RATE:0.##}%, từ {MIN:N0} đến {MAX:N0} đ";

    public EWalletChannel() : base("WALLET", "Ví điện tử") { }

    protected override decimal CalculateFee(decimal amount)
    {
        if (amount < MIN || amount > MAX)
            throw new BusinessRuleException($"Ví điện tử chỉ nhận từ {MIN:N0} đến {MAX:N0} đ mỗi giao dịch.");
        return Percent(amount, FEE_RATE);
    }
}
