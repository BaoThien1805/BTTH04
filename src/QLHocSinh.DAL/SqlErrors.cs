using Microsoft.Data.SqlClient;
using QLHocSinh.BLL;
namespace QLHocSinh.DAL;

internal static class SqlErrors
{
    public static BusinessException Translate(SqlException error) => error.Number switch
    {
        2601 or 2627 => new BusinessException("Mã đã tồn tại. Hãy nhập mã khác.", inner: error),
        547 => new BusinessException("Dữ liệu đang được tham chiếu hoặc lớp không tồn tại.", inner: error),
        _ => new BusinessException("Không truy cập được SQL Server. Kiểm tra cấu hình kết nối và xem nhật ký lỗi.", inner: error)
    };
}
