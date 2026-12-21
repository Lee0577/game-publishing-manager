namespace GamePublishing.Models;

/// <summary>Tài khoản người chơi; một người chơi có nhiều nhân vật trên các máy chủ.</summary>
public class Player : ITableRow, IEntity
{
    public static readonly string[] Headers = { "Mã", "Họ tên", "Ngày sinh", "Tuổi", "SĐT", "Trạng thái" };

    private string _fullName = "";
    private string _phone = "";
    private DateTime _birthDate;

    public string PlayerId { get; }

    public string Id => PlayerId;

    public string FullName
    {
        get => _fullName;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Họ tên không được để trống.");
            _fullName = TextRules.NormalizeName(value);
        }
    }

    public DateTime BirthDate
    {
        get => _birthDate;
        set
        {
            if (value.Date > DateTime.Today)
                throw new ArgumentException("Ngày sinh không được sau hôm nay.");
            _birthDate = value.Date;
        }
    }

    public string Phone
    {
        get => _phone;
        set => _phone = TextRules.RequirePhone(value);
    }

    public bool IsLocked { get; private set; }

    public int Age
    {
        get
        {
            DateTime today = DateTime.Today;
            int age = today.Year - BirthDate.Year;
            return BirthDate.Date > today.AddYears(-age) ? age - 1 : age;
        }
    }

    public Player(string playerId, string fullName, DateTime birthDate, string phone)
    {
        PlayerId = TextRules.RequireId(playerId, "Mã người chơi");
        FullName = fullName;
        BirthDate = birthDate;
        Phone = phone;
    }

    public void Lock() => IsLocked = true;

    public void Unlock() => IsLocked = false;

    public string[] ToRow() => new[]
    {
        PlayerId, FullName, BirthDate.ToString("dd/MM/yyyy"), Age.ToString(), Phone, IsLocked ? "Bị khóa" : "Hoạt động"
    };

    public override string ToString() => $"{PlayerId} - {FullName}";
}
