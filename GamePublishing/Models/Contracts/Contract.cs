namespace GamePublishing.Models.Contracts;

/// <summary>Hợp đồng giữa công ty phát hành và studio; mỗi lớp con là một cách tính tiền trả studio.</summary>
public abstract class Contract : ITableRow
{
    public static readonly string[] Headers = { "Mã HĐ", "Ngày ký", "Loại", "Điều khoản" };

    public string ContractId { get; }

    public DateTime SignDate { get; }

    public abstract string TypeName { get; }

    protected Contract(string contractId, DateTime signDate)
    {
        ContractId = TextRules.RequireId(contractId, "Mã hợp đồng");
        if (signDate.Date > DateTime.Today)
            throw new ArgumentException("Ngày ký hợp đồng không được sau hôm nay.");
        SignDate = signDate.Date;
    }

    /// <summary>Số tiền trả studio ứng với doanh thu lũy kế của game.</summary>
    public abstract decimal CalculatePayout(decimal revenue);

    public virtual string Describe() => $"Ký ngày {SignDate:dd/MM/yyyy}.";

    public string[] ToRow() => new[] { ContractId, SignDate.ToString("dd/MM/yyyy"), TypeName, Describe() };

    protected static decimal RequirePositive(decimal value, string name)
    {
        if (value <= 0) throw new ArgumentException($"{name} phải lớn hơn 0.");
        return value;
    }
}
