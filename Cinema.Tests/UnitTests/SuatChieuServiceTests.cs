using Cinema.BLL;
using Cinema.DAL;
using Cinema.DTOs;
using Moq;

namespace Cinema.Tests.UnitTests;

public class SuatChieuServiceTests
{
    private readonly Mock<ISuatChieuRepository> _repoMock = new();
    private readonly SuatChieuService _service;

    public SuatChieuServiceTests()
    {
        _service = new SuatChieuService(_repoMock.Object);
    }

    [Fact]
    public async Task LayDanhSachSuatChieuAsync_ReturnsShowtimesForMovie()
    {
        var showtimes = new List<SuatChieuDto>
        {
            new() { Id = 10, MovieId = 1, MovieTitle = "Mai", AuditoriumId = 2, BasePrice = 90000, Status = "Open" }
        };
        _repoMock.Setup(r => r.LayDanhSachSuatChieuAsync(1)).ReturnsAsync(showtimes);

        var result = (await _service.LayDanhSachSuatChieuAsync(1)).ToList();

        Assert.Single(result);
        Assert.Equal("Mai", result[0].MovieTitle);
        _repoMock.Verify(r => r.LayDanhSachSuatChieuAsync(1), Times.Once);
    }

    [Fact]
    public async Task LaySoDoGheAsync_ReturnsSeatMapWithDynamicPricing()
    {
        var seats = new List<SoDoGheDto>
        {
            new() { SeatId = 1, SeatCode = "A1", SeatType = "Normal", FinalPrice = 90000, BookingStatus = "Available" },
            new() { SeatId = 2, SeatCode = "G1", SeatType = "VIP", FinalPrice = 117000, BookingStatus = "Sold" }
        };
        _repoMock.Setup(r => r.LaySoDoGheAsync(10)).ReturnsAsync(seats);

        var result = (await _service.LaySoDoGheAsync(10)).ToList();

        Assert.Equal(2, result.Count);
        Assert.Equal(117000, result[1].FinalPrice);
        Assert.Equal("Sold", result[1].BookingStatus);
    }

    [Fact]
    public async Task ThemSuatChieuAsync_ValidRequest_ReturnsTrue()
    {
        var request = new SuatChieuTaoMoiRequest
        {
            MovieId = 1,
            AuditoriumId = 1,
            StartTime = DateTime.UtcNow.AddDays(1),
            EndTime = DateTime.UtcNow.AddDays(1).AddHours(2),
            BasePrice = 95000
        };
        _repoMock.Setup(r => r.ThemSuatChieuAsync(request)).ReturnsAsync(true);

        var result = await _service.ThemSuatChieuAsync(request);

        Assert.True(result);
        _repoMock.Verify(r => r.ThemSuatChieuAsync(request), Times.Once);
    }
}
