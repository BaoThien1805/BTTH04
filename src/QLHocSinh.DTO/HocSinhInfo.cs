namespace QLHocSinh.DTO;

public sealed record HocSinhInfo
{
    public string MaHS { get; init; } = "";
    public string HoTen { get; init; } = "";
    public bool GioiTinh { get; init; }
    public DateTime NgaySinh { get; init; }
    public string DiaChi { get; init; } = "";
    public double DiemTB { get; init; }
    public string MaLop { get; init; } = "";
    public string TenLop { get; init; } = "";
}
