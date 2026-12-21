namespace GamePublishing.Interfaces;

/// <summary>Đối tượng có mã định danh, lưu được trong Repository.</summary>
public interface IEntity
{
    string Id { get; }
}

/// <summary>Kho lưu các đối tượng cùng kiểu, tìm theo mã.</summary>
public interface IRepository<T> where T : class, IEntity
{
    int Count { get; }

    /// <summary>Ném DuplicateIdException nếu mã đã có.</summary>
    void Add(T item);

    /// <summary>Trả về null nếu không thấy.</summary>
    T? Find(string id);

    /// <summary>Ném NotFoundException nếu không thấy.</summary>
    T Get(string id);

    bool Remove(string id);

    IReadOnlyList<T> GetAll();

    List<T> Where(Func<T, bool> condition);
}
