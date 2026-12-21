namespace GamePublishing.Models.Channels;

public class BankChannel : PaymentChannel
{
    public const double FEE_RATE = 1.1;
    public const decimal MIN_FEE = 3_300m;
    public const decimal MIN_AMOUNT = 50_000m;

    public override string FeeRule => $"{FEE_RATE:0.##}%, tối thiểu {MIN_FEE:N0} đ";

    public BankChannel() : base("BANK", "Chuyển khoản ngân hàng") { }

    protected override decimal CalculateFee(decimal amount)
    {
        if (amount < MIN_AMOUNT)
            throw new BusinessRuleException($"Chuyển khoản ngân hàng tối thiểu {MIN_AMOUNT:N0} đ.");
        return Math.Max(MIN_FEE, Percent(amount, FEE_RATE));
    }
}
