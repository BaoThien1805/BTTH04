namespace QLHocSinh.BLL;

public sealed class BusinessException : Exception
{
    public string? Field { get; }
    public BusinessException(string message, string? field = null, Exception? inner = null)
        : base(message, inner) => Field = field;
}
