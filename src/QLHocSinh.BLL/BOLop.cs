using QLHocSinh.DTO;
namespace QLHocSinh.BLL;

public sealed class BOLop(ILopDao classes)
{
    public Task<IReadOnlyList<LopInfo>> GetAllAsync(CancellationToken ct = default) => classes.GetAllAsync(ct);
    public Task InsertAsync(LopInfo value, CancellationToken ct = default) => classes.InsertAsync(Validate(value), ct);
    public Task UpdateAsync(LopInfo value, CancellationToken ct = default) => classes.UpdateAsync(Validate(value), ct);
    public Task DeleteAsync(string id, CancellationToken ct = default) => classes.DeleteAsync(Rules.Code(id, 10, "MaLop"), ct);

    private static LopInfo Validate(LopInfo value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value with { MaLop=Rules.Code(value.MaLop, 10, "MaLop"), TenLop=Rules.Text(value.TenLop, 50, "TenLop", "Tên lớp") };
    }
}
