using Microsoft.Data.SqlClient;
namespace QLHocSinh.DAL;

public sealed class SqlConnectionFactory
{
    private readonly string _connectionString;
    public SqlConnectionFactory(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = new SqlConnectionStringBuilder(connectionString).ConnectionString;
    }
    public SqlConnection Create() => new(_connectionString);
}
