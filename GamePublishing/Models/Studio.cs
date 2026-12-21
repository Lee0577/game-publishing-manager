namespace GamePublishing.Models;

/// <summary>Một studio phát triển game, đối tác của công ty phát hành.</summary>
public class Studio : ITableRow, IEntity
{
    /// <summary>Tiêu đề cột, cùng thứ tự với ToRow().</summary>
    public static readonly string[] Headers =
    {
        "Mã", "Tên studio", "Quốc gia", "Người liên hệ", "Email", "SĐT"
    };

    private string _name = "";
    private string _country = "";
    private string _contactName = "";
    private string _email = "";
    private string _phone = "";

    public string StudioId { get; }

    public string Id => StudioId;

    public string Name
    {
        get => _name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Tên studio không được để trống.");
            _name = TextRules.CleanSpaces(value);
        }
    }

    public string Country
    {
        get => _country;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Quốc gia không được để trống.");
            _country = value.Normalize().Trim();
        }
    }

    public string ContactName
    {
        get => _contactName;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Người liên hệ không được để trống.");
            _contactName = TextRules.NormalizeName(value);
        }
    }

    public string Email
    {
        get => _email;
        set
        {
            if (string.IsNullOrWhiteSpace(value) || !value.Contains('@') || !value.Contains('.'))
                throw new ArgumentException("Email không hợp lệ (phải có '@' và '.').");
            _email = value.Trim().ToLower();
        }
    }

    public string Phone
    {
        get => _phone;
        set => _phone = TextRules.RequirePhone(value);
    }

    public Studio(string studioId, string name, string country, string contactName, string email, string phone)
    {
        StudioId = TextRules.RequireId(studioId, "Mã studio");
        Name = name;
        Country = country;
        ContactName = contactName;
        Email = email;
        Phone = phone;
    }

    public string[] ToRow() => new[] { StudioId, Name, Country, ContactName, Email, Phone };

    public override string ToString() => $"{StudioId} - {Name}";
}
