namespace GamePublishing.Exceptions;

/// <summary>Lớp cha của mọi lỗi nghiệp vụ trong hệ thống phát hành game.</summary>
public class PublishingException : Exception
{
    public PublishingException(string message) : base(message) { }

    public PublishingException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>Thêm một đối tượng có mã đã tồn tại.</summary>
public class DuplicateIdException : PublishingException
{
    public string Id { get; }

    public DuplicateIdException(string typeName, string id)
        : base($"{typeName} có mã '{id}' đã tồn tại.")
    {
        Id = id;
    }
}

/// <summary>Tìm theo mã một đối tượng bắt buộc phải có nhưng không thấy.</summary>
public class NotFoundException : PublishingException
{
    public string Id { get; }

    public NotFoundException(string typeName, string id)
        : base($"Không tìm thấy {typeName.ToLower()} có mã '{id}'.")
    {
        Id = id;
    }
}

/// <summary>Dữ liệu đúng nhưng thao tác không được phép ở trạng thái hiện tại.</summary>
public class BusinessRuleException : PublishingException
{
    public BusinessRuleException(string message) : base(message) { }
}

/// <summary>File dữ liệu thiếu, sai cấu trúc hoặc có dòng không đọc được.</summary>
public class DataFileException : PublishingException
{
    public DataFileException(string message) : base(message) { }

    public DataFileException(string message, Exception inner) : base(message, inner) { }
}
