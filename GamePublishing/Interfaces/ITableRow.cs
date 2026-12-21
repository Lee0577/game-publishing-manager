namespace GamePublishing.Interfaces;

/// <summary>Đối tượng hiển thị được thành một dòng của bảng (lưới, file Excel).</summary>
public interface ITableRow
{
    string[] ToRow();
}
