using Asp.Versioning;
using Cinema.BLL;
using Cinema.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace APICinema.Controllers
{
    [ApiVersion("1.0")]
    [Route("api/[controller]")]
    [ApiController]
    public class HoaDonController : ControllerBase
    {
        private readonly IHoaDonService _hoaDonService;
        private readonly ILogger<HoaDonController> _logger;

        public HoaDonController(IHoaDonService hoaDonService, ILogger<HoaDonController> logger)
        {
            _hoaDonService = hoaDonService;
            _logger = logger;
        }

        [HttpPost("payment")]
        [Authorize(Roles = "Admin,Staff,Customer")]
        public async Task<IActionResult> ConfirmPayment([FromBody] ThanhToanRequest request)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";
            try
            {
                var result = await _hoaDonService.ThanhToanVeAsync(request);
                _logger.LogInformation(
                    "Action={Action} UserId={UserId} ReservationId={ReservationId} PaymentMethod={PaymentMethod} Result={Result}",
                    "ThanhToan", userId, request.ReservationId, request.PaymentMethod, result ? "Success" : "Failed");

                return result ? Ok("Thanh toán thành công. Đã sinh mã QR.") : BadRequest("Thanh toán thất bại.");
            }
            catch (SqlException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Action={Action} UserId={UserId} ReservationId={ReservationId} SqlError={SqlError}",
                    "ThanhToan", userId, request.ReservationId, ex.Number);
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpPost("check-in")]
        [Authorize(Roles = "Admin,Manager,Staff")]
        public async Task<IActionResult> CheckIn([FromBody] KiemVeRequest request)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";
            try
            {
                var result = await _hoaDonService.KiemVeQrCodeAsync(request);
                _logger.LogInformation(
                    "Action={Action} UserId={UserId} QrCode={QrCode} Result={Result}",
                    "CheckIn", userId, request.QrCode, result ? "Success" : "Failed");

                return result ? Ok("Check-in hợp lệ.") : BadRequest("Mã QR không hợp lệ hoặc đã sử dụng.");
            }
            catch (SqlException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Action={Action} UserId={UserId} QrCode={QrCode} SqlError={SqlError}",
                    "CheckIn", userId, request.QrCode, ex.Number);
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpGet("{id}/export-pdf")]
        [Authorize(Roles = "Admin,Staff,Customer")]
        public async Task<IActionResult> ExportTicketPdf(Guid id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";
            try
            {
                var pdfBytes = await _hoaDonService.XuatVeHoaDonPdfAsync(id);
                if (pdfBytes == null || pdfBytes.Length == 0)
                {
                    _logger.LogWarning(
                        "Action={Action} UserId={UserId} TargetId={TargetId} Result={Result}",
                        "ExportPdf", userId, id, "NotFound");
                    return NotFound(new { Message = $"Không tìm thấy vé hoặc hóa đơn với mã '{id}'." });
                }

                _logger.LogInformation(
                    "Action={Action} UserId={UserId} TargetId={TargetId} SizeBytes={SizeBytes} Result={Result}",
                    "ExportPdf", userId, id, pdfBytes.Length, "Success");

                return File(pdfBytes, "application/pdf", $"Ve_HoaDon_{id}.pdf");
            }
            catch (SqlException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Action={Action} UserId={UserId} TargetId={TargetId} SqlError={SqlError}",
                    "ExportPdf", userId, id, ex.Number);
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }
    }
}