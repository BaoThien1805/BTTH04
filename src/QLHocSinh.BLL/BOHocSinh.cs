using QLHocSinh.DTO;
namespace QLHocSinh.BLL;

public sealed class BOHocSinh(IHocSinhDao students, ILopDao classes, TimeProvider? clock = null)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    public Task<IReadOnlyList<HocSinhInfo>> GetAllAsync(string? maLop = null, CancellationToken ct = default)
        => students.GetAllAsync(string.IsNullOrWhiteSpace(maLop) ? null : Rules.Code(maLop, 10, "MaLop"), ct);

    public Task<HocSinhInfo?> FindAsync(string id, CancellationToken ct = default)
        => students.FindAsync(Rules.Code(id, 20, "MaHS"), ct);

    public async Task InsertAsync(HocSinhInfo value, CancellationToken ct = default)
    {
        var valid = await ValidateAsync(value, ct);
        await students.InsertAsync(valid, ct);
    }

    public async Task UpdateAsync(string originalId, HocSinhInfo value, CancellationToken ct = default)
    {
        var key = Rules.Code(originalId, 20, "MaHS");
        var valid = await ValidateAsync(value, ct);
        await students.UpdateAsync(key, valid, ct);
    }

    public Task DeleteAsync(string id, CancellationToken ct = default)
        => students.DeleteAsync(Rules.Code(id, 20, "MaHS"), ct);

    private async Task<HocSinhInfo> ValidateAsync(HocSinhInfo value, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(value);
        var id = Rules.Code(value.MaHS, 20, "MaHS");
        var name = Rules.Text(value.HoTen, 50, "HoTen", "Họ tên");
        var address = value.DiaChi?.Trim() ?? "";
        if (address.Length > 150)
            throw new BusinessException("Địa chỉ tối đa 150 ký tự.", "DiaChi");
        if (!double.IsFinite(value.DiemTB) || value.DiemTB is < 0 or > 10)
            throw new BusinessException("Điểm trung bình phải từ 0 đến 10.", "DiemTB");
        if (value.NgaySinh.Date < new DateTime(1753, 1, 1) || value.NgaySinh.Date > _clock.GetLocalNow().Date)
            throw new BusinessException("Ngày sinh phải từ 01/01/1753 đến hôm nay.", "NgaySinh");
        var classId = Rules.Code(value.MaLop, 10, "MaLop");
        if (!await classes.ExistsAsync(classId, ct))
            throw new BusinessException("Lớp đã chọn không tồn tại. Hãy tải lại danh sách lớp.", "MaLop");
        return value with { MaHS=id, HoTen=name, DiaChi=address, MaLop=classId, NgaySinh=value.NgaySinh.Date };
    }
}
