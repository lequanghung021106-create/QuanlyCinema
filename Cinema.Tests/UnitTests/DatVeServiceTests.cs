using Cinema.BLL;
using Cinema.DAL;
using Cinema.DTOs;
using Moq;

namespace Cinema.Tests.UnitTests;

public class DatVeServiceTests
{
    private readonly Mock<IDatVeRepository> _repoMock = new();
    private readonly DatVeService _service;

    public DatVeServiceTests()
    {
        _service = new DatVeService(_repoMock.Object);
    }

    [Fact]
    public async Task GiuGheAsync_SeatsAvailable_ReturnsSuccess()
    {
        var reservationId = Guid.NewGuid();
        var request = new GiuGheRequest { UserId = 4, ShowtimeId = 105, SeatIds = new List<int> { 1, 2 } };
        _repoMock.Setup(r => r.GiuGheAsync(request)).ReturnsAsync(new KetQuaGiuGhe
        {
            ThanhCong = true,
            ThongBao = "Giữ ghế thành công!",
            ReservationId = reservationId
        });

        var result = await _service.GiuGheAsync(request);

        Assert.True(result.ThanhCong);
        Assert.Equal(reservationId, result.ReservationId);
    }

    [Fact]
    public async Task GiuGheAsync_SeatsAlreadyTaken_ReturnsFailure()
    {
        var request = new GiuGheRequest { UserId = 4, ShowtimeId = 105, SeatIds = new List<int> { 1 } };
        _repoMock.Setup(r => r.GiuGheAsync(request)).ReturnsAsync(new KetQuaGiuGhe
        {
            ThanhCong = false,
            ThongBao = "Ghế đã có người đặt!"
        });

        var result = await _service.GiuGheAsync(request);

        Assert.False(result.ThanhCong);
        Assert.Null(result.ReservationId);
        Assert.Contains("đã có người đặt", result.ThongBao);
    }

    [Fact]
    public async Task DoiGheAsync_ValidSeat_ReturnsTrue()
    {
        var request = new DoiGheRequest { TicketId = Guid.NewGuid(), NewSeatId = 25 };
        _repoMock.Setup(r => r.DoiGheAsync(request)).ReturnsAsync(true);

        var result = await _service.DoiGheAsync(request);

        Assert.True(result);
        _repoMock.Verify(r => r.DoiGheAsync(request), Times.Once);
    }

    [Fact]
    public async Task HoanVeAsync_ValidTicket_ReturnsRefundInfo()
    {
        var request = new HoanVeRequest { TicketId = Guid.NewGuid(), UserId = 4, Reason = "Bận đột xuất" };
        dynamic refundObj = new { Success = 1, RefundAmount = 90000m, RefundRate = 1.00m };
        _repoMock.Setup(r => r.HoanVeAsync(request)).ReturnsAsync((object)refundObj);

        var result = await _service.HoanVeAsync(request);

        Assert.NotNull(result);
        _repoMock.Verify(r => r.HoanVeAsync(request), Times.Once);
    }
}
