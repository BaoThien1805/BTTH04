using System.Text.Json;
using QLHocSinh.BLL;
using QLHocSinh.DAL;

namespace QLHocSinh.GUI;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        try
        {
            var path=Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            using var config=JsonDocument.Parse(File.ReadAllText(path));
            var connectionString=Environment.GetEnvironmentVariable("QLHOCSINH_CONNECTION_STRING")
                ?? config.RootElement.GetProperty("ConnectionString").GetString()
                ?? throw new InvalidOperationException("Thiếu ConnectionString.");
            var factory=new SqlConnectionFactory(connectionString);
            var classes=new DAOLop(factory);
            var students=new DAOHocSinh(factory);
            if (args.Contains("--check-config") || args.Contains("--self-check"))
            {
                var classCount = args.Contains("--self-check")
                    ? classes.GetAllAsync(CancellationToken.None).GetAwaiter().GetResult().Count : (int?)null;
                Console.WriteLine(JsonSerializer.Serialize(new
                {
                    level="INFO", operation="health-check", passed=true,
                    configurationValid=true, databaseChecked=classCount is not null,
                    classCount, at=DateTimeOffset.UtcNow
                }));
                return 0;
            }
            Application.Run(new MainForm(new BOHocSinh(students, classes), new BOLop(classes)));
            return 0;
        }
        catch (Exception ex)
        {
            AppLog.Error(ex);
            if (args.Length > 0)
            {
                Console.Error.WriteLine(JsonSerializer.Serialize(new
                {
                    level="ERROR", operation="health-check", passed=false,
                    errorType=ex.GetType().Name, at=DateTimeOffset.UtcNow
                }));
                return 1;
            }
            MessageBox.Show("Không khởi động được. Kiểm tra appsettings.json và nhật ký lỗi.", "BTTH04");
            return 1;
        }
    }
}
