using System.Text;
using Cinema.BLL;
using Cinema.DAL;
using Cinema.DTOs;
using Moq;

namespace Cinema.Tests.UnitTests;

public class HoaDonServiceTests
{
    private readonly Mock<IHoaDonRepository> _repoMock = new();
    private readonly HoaDonService _service;

    public HoaDonServiceTests()
    {
        _service = new HoaDonService(_repoMock.Object);
    }

    [Fact]
    public async Task ThanhToanVeAsync_ValidReservation_ReturnsTrue()
    {
        var request = new ThanhToanRequest
        {
            ReservationId = Guid.NewGuid(),
            PaymentMethod = "VNPay",
            TransactionId = "TXN_TEST_001"
        };
        _repoMock.Setup(r => r.ThanhToanVeAsync(request)).ReturnsAsync(true);

        var result = await _service.ThanhToanVeAsync(request);

        Assert.True(result);
        _repoMock.Verify(r => r.ThanhToanVeAsync(request), Times.Once);
    }

    [Fact]
    public async Task KiemVeQrCodeAsync_ValidQr_ReturnsTrue()
    {
        var request = new KiemVeRequest { QrCode = "ABC123QR" };
        _repoMock.Setup(r => r.KiemVeQrCodeAsync(request)).ReturnsAsync(true);

        var result = await _service.KiemVeQrCodeAsync(request);

        Assert.True(result);
    }

    [Fact]
    public async Task KiemVeQrCodeAsync_UsedOrInvalidQr_ReturnsFalse()
    {
        var request = new KiemVeRequest { QrCode = "INVALID_QR" };
        _repoMock.Setup(r => r.KiemVeQrCodeAsync(request)).ReturnsAsync(false);

        var result = await _service.KiemVeQrCodeAsync(request);

        Assert.False(result);
    }

    [Fact]
    public void InVePdf_ValidTicketId_ReturnsValidPdfBytes()
    {
        var ticketId = Guid.NewGuid();

        var bytes = _service.InVePdf(ticketId);
        var header = Encoding.ASCII.GetString(bytes, 0, Math.Min(5, bytes.Length));

        Assert.NotEmpty(bytes);
        Assert.True(bytes.Length > 1000, "Generated PDF should be a full valid PDF document.");
        Assert.Equal("%PDF-", header);
    }

    [Fact]
    public async Task XuatVeHoaDonPdfAsync_ValidData_ReturnsValidPdfStartingWithPdfHeader()
    {
        var targetId = Guid.NewGuid();
        var data = new ThongTinInVeHoaDonDto
        {
            ReservationId = targetId,
            ReservationCode = "RES0000001",
            InvoiceId = Guid.NewGuid(),
            InvoiceNo = "INV0000001",
            InvoiceDate = DateTime.UtcNow,
            CustomerName = "Nguyễn Văn A",
            CustomerEmail = "nguyenvana@gmail.com",
            CustomerPhone = "0912345678",
            MovieTitle = "Lật Mặt 7: Một Điều Ước",
            AuditoriumName = "Phòng Chiếu Số 1",
            StartTime = DateTime.UtcNow.AddDays(1),
            EndTime = DateTime.UtcNow.AddDays(1).AddHours(2),
            SubTotal = 180000m,
            TaxAmount = 14400m,
            TotalAmount = 194400m,
            PaymentMethod = "VNPay",
            PaymentStatus = "Success",
            ReservationStatus = "Confirmed",
            Tickets = new List<ChiTietVeInDto>
            {
                new()
                {
                    TicketId = Guid.NewGuid(),
                    SeatCode = "A1",
                    SeatType = "Normal",
                    Price = 90000m,
                    TicketStatus = "Paid",
                    QrCode = "A1B2C3D4E5F67890"
                },
                new()
                {
                    TicketId = Guid.NewGuid(),
                    SeatCode = "G5",
                    SeatType = "VIP",
                    Price = 90000m,
                    TicketStatus = "Paid",
                    QrCode = "F6E5D4C3B2A10987"
                }
            }
        };

        _repoMock.Setup(r => r.LayThongTinInPdfAsync(targetId)).ReturnsAsync(data);

        var bytes = await _service.XuatVeHoaDonPdfAsync(targetId);

        Assert.NotNull(bytes);
        Assert.True(bytes!.Length > 1000);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
        _repoMock.Verify(r => r.LayThongTinInPdfAsync(targetId), Times.Once);
    }

    [Fact]
    public async Task XuatVeHoaDonPdfAsync_NotFound_ReturnsNull()
    {
        var unknownId = Guid.NewGuid();
        _repoMock.Setup(r => r.LayThongTinInPdfAsync(unknownId)).ReturnsAsync((ThongTinInVeHoaDonDto?)null);

        var bytes = await _service.XuatVeHoaDonPdfAsync(unknownId);

        Assert.Null(bytes);
        _repoMock.Verify(r => r.LayThongTinInPdfAsync(unknownId), Times.Once);
    }
}
