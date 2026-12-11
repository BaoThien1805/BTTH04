using System.Text.Json;

namespace QLHocSinh.GUI;

internal static class AppLog
{
    public static void Error(Exception exception)
    {
        var directory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"QLHocSinhBTTH04","logs");
        try
        {
            Directory.CreateDirectory(directory);
            var entry=JsonSerializer.Serialize(new
            {
                timestamp=DateTimeOffset.UtcNow, level="ERROR",
                errorType=exception.GetType().FullName,
                causeType=exception.InnerException?.GetType().FullName,
                stackTrace=exception.StackTrace
            });
            File.AppendAllText(Path.Combine(directory,"errors.jsonl"),entry+Environment.NewLine);
        }
        catch (Exception logError) when (logError is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"Không ghi được nhật ký lỗi ({logError.GetType().Name}).", "Nhật ký");
        }
    }
}
