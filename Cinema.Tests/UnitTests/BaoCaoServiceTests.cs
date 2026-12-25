using Cinema.BLL;
using Cinema.DAL;
using Cinema.DTOs;
using Moq;
using OfficeOpenXml;

namespace Cinema.Tests.UnitTests;

public class BaoCaoServiceTests
{
    private readonly Mock<IBaoCaoRepository> _repoMock = new();
    private readonly BaoCaoService _service;

    public BaoCaoServiceTests()
    {
        _service = new BaoCaoService(_repoMock.Object);
    }

    [Fact]
    public async Task LayBaoCaoDoanhThuAsync_ReturnsMovieRevenueList()
    {
        var expected = new List<BaoCaoDoanhThuDto>
        {
            new() { MovieId = 1, Title = "Lật Mặt 7", TotalTicketsSold = 120, TotalRevenue = 12000000m }
        };
        _repoMock.Setup(r => r.LayBaoCaoDoanhThuAsync()).ReturnsAsync(expected);

        var result = (await _service.LayBaoCaoDoanhThuAsync()).ToList();

        Assert.Single(result);
        Assert.Equal(12000000m, result[0].TotalRevenue);
    }

    [Fact]
    public async Task LayBaoCaoDoanhThuTheoSuatChieuAsync_ReturnsShowtimeRevenueList()
    {
        var expected = new List<BaoCaoSuatChieuDto>
        {
            new()
            {
                ShowtimeId = 15,
                MovieTitle = "Dune 2",
                Auditorium = "Phòng Chiếu Số 1",
                StartTime = DateTime.UtcNow,
                BasePrice = 90000m,
                TotalTicketsSold = 45,
                TotalRevenue = 4500000m,
                Capacity = 100
            }
        };
        _repoMock.Setup(r => r.LayBaoCaoDoanhThuTheoSuatChieuAsync()).ReturnsAsync(expected);

        var result = (await _service.LayBaoCaoDoanhThuTheoSuatChieuAsync()).ToList();

        Assert.Single(result);
        Assert.Equal(100, result[0].Capacity);
        Assert.Equal("Dune 2", result[0].MovieTitle);
    }

    [Fact]
    public async Task XuatBaoCaoExcelAsync_ReturnsValidXlsxWithTwoSheetsAndTotals()
    {
        var movieData = new List<BaoCaoDoanhThuDto>
        {
            new() { MovieId = 1, Title = "Mai", TotalTicketsSold = 80, TotalRevenue = 8000000m },
            new() { MovieId = 2, Title = "Dune 2", TotalTicketsSold = 50, TotalRevenue = 5500000m }
        };
        var showtimeData = new List<BaoCaoSuatChieuDto>
        {
            new()
            {
                ShowtimeId = 10,
                MovieTitle = "Mai",
                Auditorium = "Phòng Chiếu Số 1",
                StartTime = new DateTime(2026, 12, 20, 19, 30, 0),
                BasePrice = 90000m,
                TotalTicketsSold = 40,
                TotalRevenue = 4000000m,
                Capacity = 100
            },
            new()
            {
                ShowtimeId = 11,
                MovieTitle = "Dune 2",
                Auditorium = "Phòng Chiếu Số 2",
                StartTime = new DateTime(2026, 12, 20, 21, 0, 0),
                BasePrice = 100000m,
                TotalTicketsSold = 50,
                TotalRevenue = 5500000m,
                Capacity = 100
            }
        };

        _repoMock.Setup(r => r.LayBaoCaoDoanhThuAsync()).ReturnsAsync(movieData);
        _repoMock.Setup(r => r.LayBaoCaoDoanhThuTheoSuatChieuAsync()).ReturnsAsync(showtimeData);

        var bytes = await _service.XuatBaoCaoExcelAsync();

        Assert.NotEmpty(bytes);
        // .xlsx là chuẩn OOXML ZIP bắt đầu bằng header 'PK' (0x50, 0x4B)
        Assert.Equal((byte)'P', bytes[0]);
        Assert.Equal((byte)'K', bytes[1]);

        using var ms = new MemoryStream(bytes);
        using var package = new ExcelPackage(ms);

        Assert.Equal(2, package.Workbook.Worksheets.Count);

        var movieSheet = package.Workbook.Worksheets["Doanh thu theo phim"];
        Assert.NotNull(movieSheet);
        Assert.Equal("BÁO CÁO DOANH THU THEO PHIM", movieSheet.Cells["A1"].GetValue<string>());
        Assert.Equal("Tên phim", movieSheet.Cells["B4"].GetValue<string>());
        Assert.Equal("Mai", movieSheet.Cells["B5"].GetValue<string>());
        Assert.Equal("SUM(C5:C6)", movieSheet.Cells["C7"].Formula);
        Assert.Equal("SUM(D5:D6)", movieSheet.Cells["D7"].Formula);
        Assert.Equal(130d, Convert.ToDouble(movieSheet.Cells["C7"].Value));
        Assert.Equal(13500000d, Convert.ToDouble(movieSheet.Cells["D7"].Value));

        var showtimeSheet = package.Workbook.Worksheets["Doanh thu theo suất chiếu"];
        Assert.NotNull(showtimeSheet);
        Assert.Equal("BÁO CÁO DOANH THU THEO SUẤT CHIẾU", showtimeSheet.Cells["A1"].GetValue<string>());
        Assert.Equal("dd/MM/yyyy HH:mm", showtimeSheet.Cells["D5"].Style.Numberformat.Format);
        Assert.Equal("SUM(F5:F6)", showtimeSheet.Cells["F7"].Formula);
        Assert.Equal("SUM(H5:H6)", showtimeSheet.Cells["H7"].Formula);
        Assert.Equal(90d, Convert.ToDouble(showtimeSheet.Cells["F7"].Value));
        Assert.Equal(9500000d, Convert.ToDouble(showtimeSheet.Cells["H7"].Value));
    }

    [Fact]
    public async Task XuatBaoCaoExcelAsync_EmptyData_ReturnsValidXlsxWithZeroTotals()
    {
        _repoMock.Setup(r => r.LayBaoCaoDoanhThuAsync()).ReturnsAsync(Array.Empty<BaoCaoDoanhThuDto>());
        _repoMock.Setup(r => r.LayBaoCaoDoanhThuTheoSuatChieuAsync()).ReturnsAsync(Array.Empty<BaoCaoSuatChieuDto>());

        var bytes = await _service.XuatBaoCaoExcelAsync();

        Assert.NotEmpty(bytes);
        Assert.Equal((byte)'P', bytes[0]);
        Assert.Equal((byte)'K', bytes[1]);

        using var ms = new MemoryStream(bytes);
        using var package = new ExcelPackage(ms);

        var movieSheet = package.Workbook.Worksheets["Doanh thu theo phim"];
        Assert.Equal(0, movieSheet.Cells["C5"].GetValue<int>());
        Assert.Equal(0m, movieSheet.Cells["D5"].GetValue<decimal>());
    }
}
