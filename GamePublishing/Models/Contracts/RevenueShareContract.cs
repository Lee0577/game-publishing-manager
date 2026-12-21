namespace GamePublishing.Models.Contracts;

/// <summary>Studio nhận một tỷ lệ phần trăm doanh thu.</summary>
public class RevenueShareContract : Contract
{
    public const double MIN_SHARE = 10;
    public const double MAX_SHARE = 70;

    private double _sharePercent;

    public double SharePercent
    {
        get => _sharePercent;
        set
        {
            if (value < MIN_SHARE || value > MAX_SHARE)
                throw new ArgumentException("Tỷ lệ chia cho studio phải từ 10% đến 70%.");
            _sharePercent = value;
        }
    }

    public override string TypeName => "Chia doanh thu";

    public RevenueShareContract(string contractId, DateTime signDate, double sharePercent)
        : base(contractId, signDate)
    {
        SharePercent = sharePercent;
    }

    public override decimal CalculatePayout(decimal revenue) => revenue * (decimal)SharePercent / 100;

    public override string Describe() => base.Describe() + $" Studio nhận {SharePercent:0.##}% doanh thu.";
}
