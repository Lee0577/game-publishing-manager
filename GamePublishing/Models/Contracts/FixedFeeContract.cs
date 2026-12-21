namespace GamePublishing.Models.Contracts;

/// <summary>Studio nhận một khoản phí bản quyền cố định, không phụ thuộc doanh thu.</summary>
public class FixedFeeContract : Contract
{
    public decimal LicenseFee { get; }

    public override string TypeName => "Phí cố định";

    public FixedFeeContract(string contractId, DateTime signDate, decimal licenseFee)
        : base(contractId, signDate)
    {
        LicenseFee = RequirePositive(licenseFee, "Phí bản quyền");
    }

    public override decimal CalculatePayout(decimal revenue) => LicenseFee;

    public override string Describe() => base.Describe() + $" Phí bản quyền cố định {LicenseFee:N0} đ.";
}
