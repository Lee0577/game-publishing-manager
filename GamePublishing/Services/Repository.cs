namespace GamePublishing.Services;

/// <summary>Kho generic dùng chung cho Game, Studio, Player, Server, PaymentChannel.</summary>
public class Repository<T> : IRepository<T> where T : class, IEntity
{
    private readonly List<T> _items = new();

    /// <summary>Tên loại đối tượng, ghép vào thông báo lỗi ("Người chơi", "Máy chủ"...).</summary>
    public string TypeName { get; }

    public int Count => _items.Count;

    public Repository(string typeName)
    {
        TypeName = typeName;
    }

    public void Add(T item)
    {
        if (Find(item.Id) != null) throw new DuplicateIdException(TypeName, item.Id);
        _items.Add(item);
    }

    public T? Find(string id)
    {
        string key = (id ?? "").Trim();
        return _items.FirstOrDefault(x => x.Id.Equals(key, StringComparison.OrdinalIgnoreCase));
    }

    public T Get(string id) => Find(id) ?? throw new NotFoundException(TypeName, (id ?? "").Trim());

    public bool Remove(string id)
    {
        T? item = Find(id);
        return item != null && _items.Remove(item);
    }

    public IReadOnlyList<T> GetAll() => _items.AsReadOnly();

    public List<T> Where(Func<T, bool> condition) => _items.Where(condition).ToList();

    /// <summary>Sắp xếp lại kho theo khóa. ToList() phải chạy trước Clear() vì LINQ thực thi trễ.</summary>
    public void Sort<TKey>(Func<T, TKey> key, bool descending = false)
    {
        List<T> sorted = descending ? _items.OrderByDescending(key).ToList()
                                    : _items.OrderBy(key).ToList();
        _items.Clear();
        _items.AddRange(sorted);
    }

    public void Clear() => _items.Clear();
}
