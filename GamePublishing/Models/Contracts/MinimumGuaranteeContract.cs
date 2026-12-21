namespace GamePublishing.Models.Contracts;

/// <summary>Chia doanh thu nhưng studio luôn nhận ít nhất mức bảo đảm.</summary>
public class MinimumGuaranteeContract : RevenueShareContract
{
    public decimal Guarantee { get; }

    public override string TypeName => "Bảo đảm tối thiểu";

    public MinimumGuaranteeContract(string contractId, DateTime signDate, double sharePercent, decimal guarantee)
        : base(contractId, signDate, sharePercent)
    {
        Guarantee = RequirePositive(guarantee, "Mức bảo đảm");
    }

    public override decimal CalculatePayout(decimal revenue) =>
        Math.Max(Guarantee, base.CalculatePayout(revenue));

    public override string Describe() => base.Describe() + $" Bảo đảm tối thiểu {Guarantee:N0} đ.";
}
