namespace QLHocSinh.BLL;

internal static class Rules
{
    public static string Code(string? value, int max, string field)
    {
        var code = Text(value, max, field, field == "MaHS" ? "Mã học sinh" : "Mã lớp");
        if (code.Any(ch => ch > 127 || char.IsControl(ch)))
            throw new BusinessException("Mã chỉ dùng ký tự ASCII và không chứa ký tự điều khiển.", field);
        return code;
    }

    public static string Text(string? value, int max, string field, string label)
    {
        var text = value?.Trim() ?? "";
        if (text.Length == 0 || text.Length > max)
            throw new BusinessException($"{label} phải có từ 1 đến {max} ký tự.", field);
        return text;
    }
}
