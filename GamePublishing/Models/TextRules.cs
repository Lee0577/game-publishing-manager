namespace GamePublishing.Models;

/// <summary>Các quy tắc chuẩn hóa chuỗi dùng chung cho Studio và Player.</summary>
internal static class TextRules
{
    /// <summary>"  kiếm   vũ " → "kiếm vũ".</summary>
    public static string CleanSpaces(string value) =>
        string.Join(" ", value.Normalize().Split(' ', StringSplitOptions.RemoveEmptyEntries));

    /// <summary>"  nguyễn   văn AN " → "Nguyễn Văn An".</summary>
    public static string NormalizeName(string name)
    {
        var words = name.Normalize().Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < words.Length; i++)
        {
            string word = words[i].ToLower();
            words[i] = char.ToUpper(word[0]) + word.Substring(1);
        }
        return string.Join(" ", words);
    }

    public static string RequirePhone(string? value)
    {
        string phone = (value ?? "").Trim();
        if (phone.Length != 10 || !phone.StartsWith('0') || !phone.All(char.IsAsciiDigit))
            throw new ArgumentException("Số điện thoại phải gồm đúng 10 chữ số và bắt đầu bằng 0.");
        return phone;
    }

    public static string RequireId(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{name} không được để trống.");
        return value.Trim().ToUpper();
    }
}
