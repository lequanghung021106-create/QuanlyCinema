using Microsoft.Data.SqlClient;

namespace APICinema
{
    public static class SqlExceptionHelper
    {
        public static string FormatMessage(SqlException ex)
        {
            if (ex.Number >= 50000)
                return ex.Message;

            return ex.Number switch
            {
                2601 or 2627 => "Dữ liệu bị trùng lặp (email, mã hoặc thông tin duy nhất đã tồn tại).",
                547 => "Dữ liệu không hợp lệ hoặc vi phạm ràng buộc dữ liệu / khóa ngoại.",
                2628 or 8152 => "Dữ liệu nhập vượt quá độ dài cho phép.",
                1205 => "Hệ thống đang xử lý giao dịch đồng thời. Vui lòng thử lại.",
                _ => $"Lỗi xử lý dữ liệu: {ex.Message}"
            };
        }
    }
}
