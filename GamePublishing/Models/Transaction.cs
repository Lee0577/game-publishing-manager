namespace GamePublishing.Models;

/// <summary>Một giao dịch nạp tiền cho nhân vật. Chỉ kênh thanh toán tạo được (constructor internal).</summary>
public class Transaction : ITableRow
{
    public static readonly string[] Headers =
    {
        "Mã GD", "Thời gian", "Kênh", "Mã NC", "Nhân vật", "Game", "Số tiền", "Phí", "Thực nhận", "Trạng thái", "Ghi chú"
    };

    private static int _counter;

    /// <summary>Số thứ tự của giao dịch tạo gần nhất.</summary>
    public static int Counter => _counter;

    public string TransactionId { get; }

    public Character Character { get; }

    public string ChannelId { get; }

    public string ChannelName { get; }

    public decimal Amount { get; }

    public DateTime Time { get; }

    public decimal Fee { get; private set; }

    public decimal Net { get; private set; }

    public TransactionStatus Status { get; private set; }

    public string Note { get; private set; }

    internal Transaction(Character character, string channelId, string channelName, decimal amount)
    {
        _counter++;
        TransactionId = "TX" + _counter.ToString("0000");
        Character = character;
        ChannelId = channelId;
        ChannelName = channelName;
        Amount = amount;
        Time = DateTime.Now;
        Status = TransactionStatus.Pending;
        Note = "";
    }

    /// <summary>Dựng lại giao dịch đã lưu khi nạp file; không đụng tới bộ đếm.</summary>
    internal Transaction(string transactionId, Character character, string channelId, string channelName,
        decimal amount, DateTime time, decimal fee, TransactionStatus status, string note)
    {
        TransactionId = TextRules.RequireId(transactionId, "Mã giao dịch");
        Character = character;
        ChannelId = channelId;
        ChannelName = channelName;
        Amount = amount;
        Time = time;
        Fee = fee;
        Net = status == TransactionStatus.Success ? amount - fee : 0;
        Status = status;
        Note = note;
    }

    /// <summary>Đặt lại bộ đếm để mã giao dịch mới nối tiếp mã cuối cùng đã có.</summary>
    internal static void SyncCounter(int last)
    {
        if (last < 0) throw new ArgumentException("Bộ đếm mã giao dịch không được âm.");
        _counter = last;
    }

    internal void MarkSuccess(decimal fee)
    {
        Fee = fee;
        Net = Amount - fee;
        Status = TransactionStatus.Success;
    }

    internal void MarkRejected(string reason)
    {
        Status = TransactionStatus.Rejected;
        Note = reason;
    }

    public string[] ToRow() => new[]
    {
        TransactionId, Time.ToString("dd/MM/yyyy HH:mm"), ChannelName, Character.Player.PlayerId, Character.Nickname,
        Character.Server.Game.Title, Amount.ToString("N0"), Fee.ToString("N0"), Net.ToString("N0"),
        Status.Display(), Note
    };
}
