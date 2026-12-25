using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using Cinema.DAL;
using Cinema.DTOs;
using OfficeOpenXml;
using OfficeOpenXml.Style;

namespace Cinema.BLL
{
    public interface IBaoCaoService
    {
        Task<IEnumerable<BaoCaoDoanhThuDto>> LayBaoCaoDoanhThuAsync();
        Task<IEnumerable<BaoCaoSuatChieuDto>> LayBaoCaoDoanhThuTheoSuatChieuAsync();
        Task<byte[]> XuatBaoCaoExcelAsync();
    }

    public class BaoCaoService : IBaoCaoService
    {
        private readonly IBaoCaoRepository _repo;

        static BaoCaoService()
        {
            ExcelPackage.License.SetNonCommercialPersonal("CinemaBooking");
        }

        public BaoCaoService(IBaoCaoRepository repo) => _repo = repo;

        public Task<IEnumerable<BaoCaoDoanhThuDto>> LayBaoCaoDoanhThuAsync() => _repo.LayBaoCaoDoanhThuAsync();
        public Task<IEnumerable<BaoCaoSuatChieuDto>> LayBaoCaoDoanhThuTheoSuatChieuAsync() => _repo.LayBaoCaoDoanhThuTheoSuatChieuAsync();

        public async Task<byte[]> XuatBaoCaoExcelAsync()
        {
            var movies = (await _repo.LayBaoCaoDoanhThuAsync() ?? Enumerable.Empty<BaoCaoDoanhThuDto>()).ToList();
            var showtimes = (await _repo.LayBaoCaoDoanhThuTheoSuatChieuAsync() ?? Enumerable.Empty<BaoCaoSuatChieuDto>()).ToList();
            var exportedAt = DateTime.Now;

            using var package = new ExcelPackage();

            BuildMovieRevenueSheet(package, movies, exportedAt);
            BuildShowtimeRevenueSheet(package, showtimes, exportedAt);

            return await package.GetAsByteArrayAsync();
        }

        private static void BuildMovieRevenueSheet(ExcelPackage package, List<BaoCaoDoanhThuDto> movies, DateTime exportedAt)
        {
            var ws = package.Workbook.Worksheets.Add("Doanh thu theo phim");
            ws.Cells.Style.Font.Name = "Arial";
            ws.Cells.Style.Font.Size = 10;

            // Tiêu đề báo cáo
            ws.Cells["A1:D1"].Merge = true;
            ws.Cells["A1"].Value = "BÁO CÁO DOANH THU THEO PHIM";
            ws.Cells["A1"].Style.Font.Size = 14;
            ws.Cells["A1"].Style.Font.Bold = true;
            ws.Cells["A1"].Style.Font.Color.SetColor(Color.FromArgb(0x1B, 0x26, 0x3B));
            ws.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            ws.Cells["A1"].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            ws.Row(1).Height = 26;

            ws.Cells["A2:D2"].Merge = true;
            ws.Cells["A2"].Value = $"Ngày xuất báo cáo: {exportedAt:dd/MM/yyyy HH:mm}";
            ws.Cells["A2"].Style.Font.Italic = true;
            ws.Cells["A2"].Style.Font.Color.SetColor(Color.FromArgb(0x47, 0x55, 0x69));
            ws.Cells["A2"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            // Header bảng
            const int headerRow = 4;
            string[] headers = { "Mã phim", "Tên phim", "Số vé đã bán", "Tổng doanh thu (VNĐ)" };
            for (int col = 1; col <= headers.Length; col++)
            {
                ws.Cells[headerRow, col].Value = headers[col - 1];
            }

            StyleHeaderRow(ws.Cells[headerRow, 1, headerRow, 4]);
            ws.Row(headerRow).Height = 22;

            // Dữ liệu
            const int startRow = 5;
            for (int i = 0; i < movies.Count; i++)
            {
                int row = startRow + i;
                var item = movies[i];

                ws.Cells[row, 1].Value = item.MovieId;
                ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                ws.Cells[row, 2].Value = item.Title;

                ws.Cells[row, 3].Value = item.TotalTicketsSold;
                ws.Cells[row, 3].Style.Numberformat.Format = "#,##0";

                ws.Cells[row, 4].Value = item.TotalRevenue;
                ws.Cells[row, 4].Style.Numberformat.Format = "#,##0";

                if (i % 2 == 1)
                {
                    var rowRange = ws.Cells[row, 1, row, 4];
                    rowRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    rowRange.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(0xF8, 0xFA, 0xFC));
                }
            }

            // Dòng Tổng cộng
            int endRow = startRow + movies.Count - 1;
            int totalRow = movies.Count > 0 ? endRow + 1 : startRow;

            ws.Cells[totalRow, 1, totalRow, 2].Merge = true;
            ws.Cells[totalRow, 1].Value = "Tổng cộng";
            ws.Cells[totalRow, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;

            if (movies.Count > 0)
            {
                ws.Cells[totalRow, 3].Formula = $"SUM(C{startRow}:C{endRow})";
                ws.Cells[totalRow, 4].Formula = $"SUM(D{startRow}:D{endRow})";
            }
            else
            {
                ws.Cells[totalRow, 3].Value = 0;
                ws.Cells[totalRow, 4].Value = 0m;
            }

            ws.Cells[totalRow, 3].Style.Numberformat.Format = "#,##0";
            ws.Cells[totalRow, 4].Style.Numberformat.Format = "#,##0";
            StyleTotalRow(ws.Cells[totalRow, 1, totalRow, 4]);
            ws.Row(totalRow).Height = 22;

            ApplyTableBorders(ws.Cells[headerRow, 1, totalRow, 4]);
            ws.Calculate();
            ws.Cells[headerRow, 1, totalRow, 4].AutoFitColumns(12, 45);
        }

        private static void BuildShowtimeRevenueSheet(ExcelPackage package, List<BaoCaoSuatChieuDto> showtimes, DateTime exportedAt)
        {
            var ws = package.Workbook.Worksheets.Add("Doanh thu theo suất chiếu");
            ws.Cells.Style.Font.Name = "Arial";
            ws.Cells.Style.Font.Size = 10;

            // Tiêu đề báo cáo
            ws.Cells["A1:H1"].Merge = true;
            ws.Cells["A1"].Value = "BÁO CÁO DOANH THU THEO SUẤT CHIẾU";
            ws.Cells["A1"].Style.Font.Size = 14;
            ws.Cells["A1"].Style.Font.Bold = true;
            ws.Cells["A1"].Style.Font.Color.SetColor(Color.FromArgb(0x1B, 0x26, 0x3B));
            ws.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            ws.Cells["A1"].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            ws.Row(1).Height = 26;

            ws.Cells["A2:H2"].Merge = true;
            ws.Cells["A2"].Value = $"Ngày xuất báo cáo: {exportedAt:dd/MM/yyyy HH:mm}";
            ws.Cells["A2"].Style.Font.Italic = true;
            ws.Cells["A2"].Style.Font.Color.SetColor(Color.FromArgb(0x47, 0x55, 0x69));
            ws.Cells["A2"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            // Header bảng
            const int headerRow = 4;
            string[] headers =
            {
                "Mã suất",
                "Tên phim",
                "Phòng chiếu",
                "Giờ chiếu",
                "Giá gốc (VNĐ)",
                "Số vé bán",
                "Sức chứa",
                "Doanh thu (VNĐ)"
            };
            for (int col = 1; col <= headers.Length; col++)
            {
                ws.Cells[headerRow, col].Value = headers[col - 1];
            }

            StyleHeaderRow(ws.Cells[headerRow, 1, headerRow, 8]);
            ws.Row(headerRow).Height = 22;

            // Dữ liệu
            const int startRow = 5;
            for (int i = 0; i < showtimes.Count; i++)
            {
                int row = startRow + i;
                var item = showtimes[i];

                ws.Cells[row, 1].Value = item.ShowtimeId;
                ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                ws.Cells[row, 2].Value = item.MovieTitle;
                ws.Cells[row, 3].Value = item.Auditorium;

                ws.Cells[row, 4].Value = item.StartTime;
                ws.Cells[row, 4].Style.Numberformat.Format = "dd/MM/yyyy HH:mm";
                ws.Cells[row, 4].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                ws.Cells[row, 5].Value = item.BasePrice;
                ws.Cells[row, 5].Style.Numberformat.Format = "#,##0";

                ws.Cells[row, 6].Value = item.TotalTicketsSold;
                ws.Cells[row, 6].Style.Numberformat.Format = "#,##0";

                ws.Cells[row, 7].Value = item.Capacity;
                ws.Cells[row, 7].Style.Numberformat.Format = "#,##0";

                ws.Cells[row, 8].Value = item.TotalRevenue;
                ws.Cells[row, 8].Style.Numberformat.Format = "#,##0";

                if (i % 2 == 1)
                {
                    var rowRange = ws.Cells[row, 1, row, 8];
                    rowRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    rowRange.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(0xF8, 0xFA, 0xFC));
                }
            }

            // Dòng Tổng cộng
            int endRow = startRow + showtimes.Count - 1;
            int totalRow = showtimes.Count > 0 ? endRow + 1 : startRow;

            ws.Cells[totalRow, 1, totalRow, 5].Merge = true;
            ws.Cells[totalRow, 1].Value = "Tổng cộng";
            ws.Cells[totalRow, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Right;

            if (showtimes.Count > 0)
            {
                ws.Cells[totalRow, 6].Formula = $"SUM(F{startRow}:F{endRow})";
                ws.Cells[totalRow, 7].Formula = $"SUM(G{startRow}:G{endRow})";
                ws.Cells[totalRow, 8].Formula = $"SUM(H{startRow}:H{endRow})";
            }
            else
            {
                ws.Cells[totalRow, 6].Value = 0;
                ws.Cells[totalRow, 7].Value = 0;
                ws.Cells[totalRow, 8].Value = 0m;
            }

            ws.Cells[totalRow, 6].Style.Numberformat.Format = "#,##0";
            ws.Cells[totalRow, 7].Style.Numberformat.Format = "#,##0";
            ws.Cells[totalRow, 8].Style.Numberformat.Format = "#,##0";
            StyleTotalRow(ws.Cells[totalRow, 1, totalRow, 8]);
            ws.Row(totalRow).Height = 22;

            ApplyTableBorders(ws.Cells[headerRow, 1, totalRow, 8]);
            ws.Calculate();
            ws.Cells[headerRow, 1, totalRow, 8].AutoFitColumns(12, 42);
        }

        private static void StyleHeaderRow(ExcelRange range)
        {
            range.Style.Font.Bold = true;
            range.Style.Font.Color.SetColor(Color.FromArgb(0x1B, 0x26, 0x3B));
            range.Style.Fill.PatternType = ExcelFillStyle.Solid;
            range.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(0xD9, 0xE2, 0xEC));
            range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            range.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
        }

        private static void StyleTotalRow(ExcelRange range)
        {
            range.Style.Font.Bold = true;
            range.Style.Font.Color.SetColor(Color.FromArgb(0x1B, 0x26, 0x3B));
            range.Style.Fill.PatternType = ExcelFillStyle.Solid;
            range.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(0xEE, 0xF2, 0xF6));
            range.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
        }

        private static void ApplyTableBorders(ExcelRange range)
        {
            var borderColor = Color.FromArgb(0x94, 0xA3, 0xB8);
            range.Style.Border.Top.Style = ExcelBorderStyle.Thin;
            range.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
            range.Style.Border.Left.Style = ExcelBorderStyle.Thin;
            range.Style.Border.Right.Style = ExcelBorderStyle.Thin;
            range.Style.Border.Top.Color.SetColor(borderColor);
            range.Style.Border.Bottom.Color.SetColor(borderColor);
            range.Style.Border.Left.Color.SetColor(borderColor);
            range.Style.Border.Right.Color.SetColor(borderColor);
        }
    }
}