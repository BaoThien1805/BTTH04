using System.Data;
using Microsoft.Data.SqlClient;
using QLHocSinh.BLL;
using QLHocSinh.DTO;
namespace QLHocSinh.DAL;

public sealed class DAOHocSinh(SqlConnectionFactory factory) : IHocSinhDao
{
    private const string SelectSql = """
        SELECT h.MaHS,h.HoTen,h.GioiTinh,h.NgaySinh,h.DiaChi,h.DiemTB,h.MaLop,l.TenLop
        FROM dbo.HOCSINH h JOIN dbo.LOP l ON l.MaLop=h.MaLop
        """;

    public async Task<IReadOnlyList<HocSinhInfo>> GetAllAsync(string? maLop, CancellationToken ct)
    {
        var sql = SelectSql + (maLop is null ? "" : " WHERE h.MaLop=@MaLop") + " ORDER BY h.MaHS;";
        await using var connection = factory.Create();
        try
        {
            await connection.OpenAsync(ct);
            await using var command = new SqlCommand(sql, connection);
            if (maLop is not null) command.Parameters.Add("@MaLop", SqlDbType.VarChar, 10).Value = maLop;
            await using var reader = await command.ExecuteReaderAsync(ct);
            var items = new List<HocSinhInfo>();
            while (await reader.ReadAsync(ct)) items.Add(Read(reader));
            return items;
        }
        catch (SqlException ex) { throw SqlErrors.Translate(ex); }
    }

    public async Task<HocSinhInfo?> FindAsync(string maHs, CancellationToken ct)
    {
        await using var connection = factory.Create();
        try
        {
            await connection.OpenAsync(ct);
            await using var command = new SqlCommand(SelectSql + " WHERE h.MaHS=@MaHS;", connection);
            command.Parameters.Add("@MaHS", SqlDbType.VarChar, 20).Value = maHs;
            await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, ct);
            return await reader.ReadAsync(ct) ? Read(reader) : null;
        }
        catch (SqlException ex) { throw SqlErrors.Translate(ex); }
    }

    public Task InsertAsync(HocSinhInfo student, CancellationToken ct)
        => WriteAsync("""
            INSERT INTO dbo.HOCSINH(MaHS,HoTen,GioiTinh,NgaySinh,DiaChi,DiemTB,MaLop)
            VALUES(@MaHS,@HoTen,@GioiTinh,@NgaySinh,@DiaChi,@DiemTB,@MaLop);
            """, student, null, ct);

    public Task UpdateAsync(string originalId, HocSinhInfo student, CancellationToken ct)
        => WriteAsync("""
            UPDATE dbo.HOCSINH SET MaHS=@MaHS,HoTen=@HoTen,GioiTinh=@GioiTinh,
            NgaySinh=@NgaySinh,DiaChi=@DiaChi,DiemTB=@DiemTB,MaLop=@MaLop WHERE MaHS=@MaHSGoc;
            """, student, originalId, ct);

    private async Task WriteAsync(string sql, HocSinhInfo student, string? originalId, CancellationToken ct)
    {
        await using var connection = factory.Create();
        try
        {
            await connection.OpenAsync(ct);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@MaHS", SqlDbType.VarChar, 20).Value = student.MaHS;
            command.Parameters.Add("@HoTen", SqlDbType.NVarChar, 50).Value = student.HoTen;
            command.Parameters.Add("@GioiTinh", SqlDbType.Bit).Value = student.GioiTinh;
            command.Parameters.Add("@NgaySinh", SqlDbType.DateTime).Value = student.NgaySinh.Date;
            command.Parameters.Add("@DiaChi", SqlDbType.NVarChar, 150).Value = student.DiaChi;
            command.Parameters.Add("@DiemTB", SqlDbType.Float).Value = student.DiemTB;
            command.Parameters.Add("@MaLop", SqlDbType.VarChar, 10).Value = student.MaLop;
            if (originalId is not null) command.Parameters.Add("@MaHSGoc", SqlDbType.VarChar, 20).Value = originalId;
            if (await command.ExecuteNonQueryAsync(ct) == 0)
                throw new BusinessException("Hồ sơ đã bị xóa hoặc đổi mã trong một phiên khác. Hãy tải lại.");
        }
        catch (SqlException ex) { throw SqlErrors.Translate(ex); }
    }

    public async Task DeleteAsync(string maHs, CancellationToken ct)
    {
        await using var connection = factory.Create();
        try
        {
            await connection.OpenAsync(ct);
            await using var command = new SqlCommand("DELETE FROM dbo.HOCSINH WHERE MaHS=@MaHS;", connection);
            command.Parameters.Add("@MaHS", SqlDbType.VarChar, 20).Value = maHs;
            if (await command.ExecuteNonQueryAsync(ct) == 0) throw new BusinessException("Không tìm thấy hồ sơ cần xóa.");
        }
        catch (SqlException ex) { throw SqlErrors.Translate(ex); }
    }

    private static HocSinhInfo Read(SqlDataReader r) => new()
    {
        MaHS=r.GetString(0), HoTen=r.GetString(1), GioiTinh=r.GetBoolean(2),
        NgaySinh=r.GetDateTime(3), DiaChi=r.IsDBNull(4) ? "" : r.GetString(4),
        DiemTB=r.GetDouble(5), MaLop=r.GetString(6), TenLop=r.GetString(7)
    };
}
