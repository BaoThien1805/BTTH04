using QLHocSinh.DTO;
namespace QLHocSinh.BLL;

public interface IHocSinhDao
{
    Task<IReadOnlyList<HocSinhInfo>> GetAllAsync(string? maLop, CancellationToken ct);
    Task<HocSinhInfo?> FindAsync(string maHs, CancellationToken ct);
    Task InsertAsync(HocSinhInfo student, CancellationToken ct);
    Task UpdateAsync(string originalId, HocSinhInfo student, CancellationToken ct);
    Task DeleteAsync(string maHs, CancellationToken ct);
}
