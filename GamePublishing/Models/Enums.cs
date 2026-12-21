namespace GamePublishing.Models;

public enum Genre { RolePlaying, Strategy, Shooter, Moba, Card }

public enum GameStatus { Pending, Live, Closed }

public enum TransactionStatus { Pending, Success, Rejected }

/// <summary>Tên tiếng Việt của các enum.</summary>
public static class EnumDisplay
{
    public static string Display(this Genre genre) => genre switch
    {
        Genre.RolePlaying => "Nhập vai",
        Genre.Strategy => "Chiến thuật",
        Genre.Shooter => "Bắn súng",
        Genre.Moba => "MOBA",
        Genre.Card => "Thẻ bài",
        _ => genre.ToString()
    };

    public static string Display(this GameStatus status) => status switch
    {
        GameStatus.Pending => "Chờ cấp phép",
        GameStatus.Live => "Đang phát hành",
        GameStatus.Closed => "Đã đóng",
        _ => status.ToString()
    };

    public static string Display(this TransactionStatus status) => status switch
    {
        TransactionStatus.Pending => "Chờ xử lý",
        TransactionStatus.Success => "Thành công",
        TransactionStatus.Rejected => "Từ chối",
        _ => status.ToString()
    };

    /// <summary>Tên hiển thị của một giá trị enum bất kỳ, dùng khi kiểu enum là tham số generic.</summary>
    public static string Text(Enum value) => value switch
    {
        Genre genre => genre.Display(),
        GameStatus status => status.Display(),
        TransactionStatus status => status.Display(),
        _ => value.ToString()
    };
}
