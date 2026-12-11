using QLHocSinh.DTO;
namespace QLHocSinh.BLL;

public interface ILopDao
{
    Task<IReadOnlyList<LopInfo>> GetAllAsync(CancellationToken ct);
    Task<bool> ExistsAsync(string maLop, CancellationToken ct);
    Task InsertAsync(LopInfo value, CancellationToken ct);
    Task UpdateAsync(LopInfo value, CancellationToken ct);
    Task DeleteAsync(string maLop, CancellationToken ct);
}
