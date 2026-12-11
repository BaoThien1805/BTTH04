using System.Data;
using Microsoft.Data.SqlClient;
using QLHocSinh.BLL;
using QLHocSinh.DTO;
namespace QLHocSinh.DAL;

public sealed class DAOLop(SqlConnectionFactory factory) : ILopDao
{
    public async Task<IReadOnlyList<LopInfo>> GetAllAsync(CancellationToken ct)
    {
        await using var connection = factory.Create();
        try
        {
            await connection.OpenAsync(ct);
            await using var command = new SqlCommand("SELECT MaLop,TenLop FROM dbo.LOP ORDER BY MaLop;", connection);
            await using var reader = await command.ExecuteReaderAsync(ct);
            var items = new List<LopInfo>();
            while (await reader.ReadAsync(ct)) items.Add(new LopInfo { MaLop=reader.GetString(0), TenLop=reader.GetString(1) });
            return items;
        }
        catch (SqlException ex) { throw SqlErrors.Translate(ex); }
    }

    public async Task<bool> ExistsAsync(string maLop, CancellationToken ct)
    {
        await using var connection = factory.Create();
        try
        {
            await connection.OpenAsync(ct);
            await using var command = new SqlCommand("SELECT 1 FROM dbo.LOP WHERE MaLop=@MaLop;", connection);
            command.Parameters.Add("@MaLop", SqlDbType.VarChar, 10).Value = maLop;
            return await command.ExecuteScalarAsync(ct) is not null;
        }
        catch (SqlException ex) { throw SqlErrors.Translate(ex); }
    }

    public Task InsertAsync(LopInfo value, CancellationToken ct)
        => WriteAsync("INSERT INTO dbo.LOP(MaLop,TenLop) VALUES(@MaLop,@TenLop);", value, ct);
    public Task UpdateAsync(LopInfo value, CancellationToken ct)
        => WriteAsync("UPDATE dbo.LOP SET TenLop=@TenLop WHERE MaLop=@MaLop;", value, ct);
    public Task DeleteAsync(string maLop, CancellationToken ct)
        => WriteAsync("DELETE FROM dbo.LOP WHERE MaLop=@MaLop;", new LopInfo { MaLop=maLop }, ct);

    private async Task WriteAsync(string sql, LopInfo value, CancellationToken ct)
    {
        await using var connection = factory.Create();
        try
        {
            await connection.OpenAsync(ct);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add("@MaLop", SqlDbType.VarChar, 10).Value = value.MaLop;
            command.Parameters.Add("@TenLop", SqlDbType.NVarChar, 50).Value = value.TenLop;
            if (await command.ExecuteNonQueryAsync(ct) == 0) throw new BusinessException("Không tìm thấy lớp học.");
        }
        catch (SqlException ex) { throw SqlErrors.Translate(ex); }
    }
}
