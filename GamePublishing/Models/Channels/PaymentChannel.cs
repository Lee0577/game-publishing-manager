using GamePublishing.Services;

namespace GamePublishing.Models.Channels;

/// <summary>
/// Kênh thanh toán. Process() là Template Method: quy trình nạp cố định ở lớp cha,
/// lớp con chỉ quyết định bước tính phí.
/// </summary>
public abstract class PaymentChannel : ITableRow, IEntity
{
    /// <summary>Hạn mức nạp mỗi tháng của người chơi dưới 18 tuổi, tính trên mọi game và mọi kênh.</summary>
    public const decimal MINOR_MONTHLY_LIMIT = 1_000_000m;

    public static readonly string[] Headers =
    {
        "Mã", "Tên kênh", "Biểu phí", "Số GD", "Thành công", "Tổng nạp", "Tổng phí"
    };

    private readonly List<Transaction> _history = new();
    private Publisher? _owner;

    public string ChannelId { get; }

    public string Id => ChannelId;

    public string Name { get; }

    public IReadOnlyList<Transaction> History => _history.AsReadOnly();

    public abstract string FeeRule { get; }

    protected Publisher Owner =>
        _owner ?? throw new BusinessRuleException("Kênh chưa được gắn vào công ty phát hành.");

    protected PaymentChannel(string channelId, string name)
    {
        ChannelId = channelId;
        Name = name;
    }

    internal void AttachTo(Publisher publisher) => _owner = publisher;

    /// <summary>Giao dịch thành công hay bị từ chối đều được lưu vào lịch sử của kênh.</summary>
    public Transaction Process(Character character, decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(null, "Số tiền nạp phải lớn hơn 0.");

        var tx = new Transaction(character, ChannelId, Name, amount);
        try
        {
            Player player = character.Player;
            Game game = character.Server.Game;
            if (player.IsLocked)
                throw new BusinessRuleException("Tài khoản đang bị khóa.");
            if (game.Status == GameStatus.Pending)
                throw new BusinessRuleException("Game chưa phát hành.");
            if (game.Status == GameStatus.Closed)
                throw new BusinessRuleException("Game đã đóng.");
            if (player.Age < 18)
            {
                decimal used = Owner.TopUpInMonth(player, tx.Time.Year, tx.Time.Month);
                if (used + amount > MINOR_MONTHLY_LIMIT)
                    throw new BusinessRuleException(
                        $"Người chơi dưới 18 tuổi chỉ được nạp tối đa {MINOR_MONTHLY_LIMIT:N0} đ mỗi tháng (đã nạp {used:N0}).");
            }

            decimal fee = CalculateFee(amount);
            character.AddTopUp(amount, tx.Time);
            game.AddRevenue(amount - fee);
            tx.MarkSuccess(fee);
        }
        catch (BusinessRuleException ex)
        {
            tx.MarkRejected(ex.Message);
        }
        _history.Add(tx);
        return tx;
    }

    /// <summary>
    /// Dựng lại giao dịch đã lưu khi nạp file. Phí, thời gian, trạng thái giữ nguyên; doanh thu game
    /// không cộng lại vì đã được lưu trực tiếp.
    /// </summary>
    internal Transaction RestoreTransaction(string transactionId, Character character, decimal amount,
        DateTime time, decimal fee, TransactionStatus status, string note)
    {
        var tx = new Transaction(transactionId, character, ChannelId, Name, amount, time, fee, status, note);
        _history.Add(tx);
        if (status == TransactionStatus.Success) character.AddTopUp(amount, time);
        return tx;
    }

    /// <summary>Ném BusinessRuleException nếu kênh không nhận số tiền này.</summary>
    protected abstract decimal CalculateFee(decimal amount);

    protected static decimal Percent(decimal amount, double rate) => Math.Round(amount * (decimal)rate / 100, 0);

    public string[] ToRow()
    {
        var success = _history.Where(t => t.Status == TransactionStatus.Success).ToList();
        return new[]
        {
            ChannelId, Name, FeeRule, _history.Count.ToString(), success.Count.ToString(),
            success.Sum(t => t.Amount).ToString("N0"), success.Sum(t => t.Fee).ToString("N0")
        };
    }

    public override string ToString() => $"{Name} ({FeeRule})";
}
