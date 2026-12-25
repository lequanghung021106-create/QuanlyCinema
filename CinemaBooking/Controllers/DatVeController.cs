using Asp.Versioning;
using Cinema.BLL;
using Cinema.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using System.Security.Claims;
using System.Threading.Tasks;

namespace APICinema.Controllers
{
    [ApiVersion("1.0")]
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin,Staff,Customer")]
    public class DatVeController : ControllerBase
    {
        private readonly IDatVeService _datVeService;
        private readonly ILogger<DatVeController> _logger;

        public DatVeController(IDatVeService datVeService, ILogger<DatVeController> logger)
        {
            _datVeService = datVeService;
            _logger = logger;
        }

        [HttpPost("hold-seats")]
        public async Task<IActionResult> HoldSeats([FromBody] GiuGheRequest request)
        {
            try
            {
                if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId) && request.UserId == 0)
                {
                    request.UserId = userId;
                }

                var result = await _datVeService.GiuGheAsync(request);
                if (!result.ThanhCong)
                {
                    _logger.LogWarning(
                        "Action={Action} UserId={UserId} ShowtimeId={ShowtimeId} SeatCount={SeatCount} Result={Result} Reason={Reason}",
                        "GiuGhe", request.UserId, request.ShowtimeId, request.SeatIds?.Count ?? 0, "Failed", result.ThongBao);
                    return BadRequest(result.ThongBao);
                }

                _logger.LogInformation(
                    "Action={Action} UserId={UserId} ShowtimeId={ShowtimeId} ReservationId={ReservationId} SeatCount={SeatCount} Result={Result}",
                    "GiuGhe", request.UserId, request.ShowtimeId, result.ReservationId, request.SeatIds?.Count ?? 0, "Success");

                return Ok(result);
            }
            catch (SqlException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Action={Action} UserId={UserId} ShowtimeId={ShowtimeId} SqlError={SqlError}",
                    "GiuGhe", request.UserId, request.ShowtimeId, ex.Number);
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpPost("refund")]
        public async Task<IActionResult> RefundTicket([FromBody] HoanVeRequest request)
        {
            try
            {
                if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId) && request.UserId == 0)
                {
                    request.UserId = userId;
                }

                var result = await _datVeService.HoanVeAsync(request);
                _logger.LogInformation(
                    "Action={Action} UserId={UserId} TicketId={TicketId} Result={Result}",
                    "HoanVe", request.UserId, request.TicketId, "Success");

                return Ok(result);
            }
            catch (SqlException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Action={Action} UserId={UserId} TicketId={TicketId} SqlError={SqlError}",
                    "HoanVe", request.UserId, request.TicketId, ex.Number);
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpPost("change-seat")]
        public async Task<IActionResult> ChangeSeat([FromBody] DoiGheRequest request)
        {
            try
            {
                var result = await _datVeService.DoiGheAsync(request);
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";

                _logger.LogInformation(
                    "Action={Action} UserId={UserId} TicketId={TicketId} NewSeatId={NewSeatId} Result={Result}",
                    "DoiGhe", userId, request.TicketId, request.NewSeatId, result ? "Success" : "Failed");

                return result ? Ok("Đổi ghế thành công.") : BadRequest("Ghế mới đã có người đặt hoặc không hợp lệ.");
            }
            catch (SqlException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Action={Action} TicketId={TicketId} NewSeatId={NewSeatId} SqlError={SqlError}",
                    "DoiGhe", request.TicketId, request.NewSeatId, ex.Number);
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }
    }
}