namespace GamePublishing.Models.Channels;

public class ScratchCardChannel : PaymentChannel
{
    public const double FEE_RATE = 15;

    public static readonly decimal[] DENOMINATIONS = { 10_000, 20_000, 50_000, 100_000, 200_000, 500_000 };

    public override string FeeRule => $"{FEE_RATE:0.##}%, chỉ nhận đúng mệnh giá thẻ";

    public ScratchCardChannel() : base("CARD", "Thẻ cào") { }

    protected override decimal CalculateFee(decimal amount)
    {
        if (!DENOMINATIONS.Contains(amount))
            throw new BusinessRuleException("Mệnh giá thẻ không hợp lệ.");
        return Percent(amount, FEE_RATE);
    }
}
