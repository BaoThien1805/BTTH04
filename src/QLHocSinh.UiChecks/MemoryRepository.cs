using QLHocSinh.BLL;
using QLHocSinh.DTO;

namespace QLHocSinh.UiChecks;

internal sealed class MemoryRepository:IHocSinhDao,ILopDao
{
    public Dictionary<string,HocSinhInfo> Students { get; }=new(StringComparer.OrdinalIgnoreCase);
    private readonly LopInfo _class=new() {MaLop="DEMO10",TenLop="Lớp giả lập 10"};
    public Task<IReadOnlyList<HocSinhInfo>> GetAllAsync(string? maLop,CancellationToken ct)
        => Task.FromResult<IReadOnlyList<HocSinhInfo>>(Students.Values.Where(s=>maLop is null || s.MaLop==maLop).ToList());
    public Task<HocSinhInfo?> FindAsync(string id,CancellationToken ct)
        => Task.FromResult(Students.GetValueOrDefault(id));
    public Task InsertAsync(HocSinhInfo value,CancellationToken ct)
    {
        if (!Students.TryAdd(value.MaHS,value with {TenLop=_class.TenLop})) throw new BusinessException("Duplicate fixture ID.");
        return Task.CompletedTask;
    }
    public Task UpdateAsync(string originalId,HocSinhInfo value,CancellationToken ct)
    {
        if (!Students.ContainsKey(originalId)) throw new BusinessException("Fixture not found.");
        if (!string.Equals(originalId,value.MaHS,StringComparison.OrdinalIgnoreCase) && Students.ContainsKey(value.MaHS))
            throw new BusinessException("Duplicate fixture ID.");
        Students.Remove(originalId);Students[value.MaHS]=value with {TenLop=_class.TenLop};
        return Task.CompletedTask;
    }
    public Task DeleteAsync(string id,CancellationToken ct)
    {
        if (!Students.Remove(id)) throw new BusinessException("Fixture not found.");
        return Task.CompletedTask;
    }
    public Task<IReadOnlyList<LopInfo>> GetAllAsync(CancellationToken ct)
        => Task.FromResult<IReadOnlyList<LopInfo>>([_class]);
    public Task<bool> ExistsAsync(string id,CancellationToken ct)=>Task.FromResult(id==_class.MaLop);
    public Task InsertAsync(LopInfo value,CancellationToken ct)=>throw new NotSupportedException("Class fixture is fixed.");
    public Task UpdateAsync(LopInfo value,CancellationToken ct)=>throw new NotSupportedException("Class fixture is fixed.");
    Task ILopDao.DeleteAsync(string id,CancellationToken ct)=>throw new NotSupportedException("Class fixture is fixed.");
}
