using Asp.Versioning;
using Cinema.BLL;
using Cinema.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace APICinema.Controllers
{
    [ApiVersion("1.0")]
    [Route("api/[controller]")]
    [ApiController]
    public class NguoiDungController : ControllerBase
    {
        private readonly INguoiDungService _nguoiDungService;
        private readonly IConfiguration _config;
        private readonly ILogger<NguoiDungController> _logger;

        public NguoiDungController(
            INguoiDungService nguoiDungService,
            IConfiguration config,
            ILogger<NguoiDungController> logger)
        {
            _nguoiDungService = nguoiDungService;
            _config = config;
            _logger = logger;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] DangNhapRequest request)
        {
            try
            {
                var user = await _nguoiDungService.DangNhapAsync(request);
                if (user == null)
                {
                    _logger.LogWarning("Action={Action} Email={Email} Result={Result}", "Login", request.Email, "Failed");
                    return Unauthorized("Sai email hoặc mật khẩu.");
                }

                var keyStr = _config["Jwt:Key"] ?? "SecretKeyMacDinhDaiHon32KyTu123456789";
                var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyStr));
                var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

                var claims = new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, user.TenVaiTro)
                };

                var token = new JwtSecurityToken(
                    issuer: _config["Jwt:Issuer"],
                    audience: _config["Jwt:Audience"],
                    claims: claims,
                    expires: DateTime.UtcNow.AddHours(24),
                    signingCredentials: credentials);

                _logger.LogInformation(
                    "Action={Action} UserId={UserId} Email={Email} Role={Role} Result={Result}",
                    "Login", user.Id, user.Email, user.TenVaiTro, "Success");

                return Ok(new { Token = new JwtSecurityTokenHandler().WriteToken(token) });
            }
            catch (SqlException ex)
            {
                _logger.LogWarning(ex, "Action={Action} Email={Email} SqlError={SqlError}", "Login", request.Email, ex.Number);
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Register([FromBody] DangKyRequest request)
        {
            try
            {
                var (thanhCong, thongBao) = await _nguoiDungService.DangKyAsync(request);
                if (!thanhCong)
                {
                    _logger.LogWarning("Action={Action} Email={Email} Result={Result} Reason={Reason}", "Register", request.Email, "Failed", thongBao);
                    return BadRequest(thongBao);
                }

                _logger.LogInformation("Action={Action} Email={Email} Role={Role} Result={Result}", "Register", request.Email, "Customer", "Success");
                return Ok(new { Message = thongBao });
            }
            catch (SqlException ex)
            {
                _logger.LogWarning(ex, "Action={Action} Email={Email} SqlError={SqlError}", "Register", request.Email, ex.Number);
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpPost("forgot-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword([FromBody] QuenMatKhauRequest request)
        {
            try
            {
                var res = await _nguoiDungService.QuenMatKhauAsync(request);
                if (res == null)
                {
                    _logger.LogWarning("Action={Action} Email={Email} Result={Result}", "ForgotPassword", request.Email, "NotFound");
                    return BadRequest("Email không tồn tại hoặc tài khoản đã bị khóa.");
                }

                _logger.LogInformation("Action={Action} Email={Email} ExpiresAt={ExpiresAt} Result={Result}", "ForgotPassword", request.Email, res.ExpiresAt, "Success");
                return Ok(res);
            }
            catch (SqlException ex)
            {
                _logger.LogWarning(ex, "Action={Action} Email={Email} SqlError={SqlError}", "ForgotPassword", request.Email, ex.Number);
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword([FromBody] DatLaiMatKhauRequest request)
        {
            try
            {
                var (thanhCong, thongBao) = await _nguoiDungService.DatLaiMatKhauAsync(request);
                if (!thanhCong)
                {
                    _logger.LogWarning("Action={Action} Result={Result} Reason={Reason}", "ResetPassword", "Failed", thongBao);
                    return BadRequest(thongBao);
                }

                _logger.LogInformation("Action={Action} Result={Result}", "ResetPassword", "Success");
                return Ok(new { Message = thongBao });
            }
            catch (SqlException ex)
            {
                _logger.LogWarning(ex, "Action={Action} SqlError={SqlError}", "ResetPassword", ex.Number);
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetUsers([FromQuery] TimKiemNguoiDungRequest request)
        {
            try
            {
                return Ok(await _nguoiDungService.LayDanhSachNguoiDungAsync(request));
            }
            catch (SqlException ex)
            {
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateUser([FromBody] NguoiDungTaoMoiRequest request)
        {
            try
            {
                var res = await _nguoiDungService.ThemNguoiDungAsync(request);
                return res ? Ok("Thêm người dùng thành công.") : BadRequest("Thêm thất bại.");
            }
            catch (SqlException ex)
            {
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] NguoiDungCapNhatRequest request)
        {
            try
            {
                request.Id = id;
                var res = await _nguoiDungService.SuaNguoiDungAsync(request);
                return res ? Ok("Cập nhật thành công.") : BadRequest("Cập nhật thất bại.");
            }
            catch (SqlException ex)
            {
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            try
            {
                var res = await _nguoiDungService.XoaNguoiDungAsync(id);
                return res ? Ok("Xóa mềm người dùng thành công.") : BadRequest("Xóa thất bại.");
            }
            catch (SqlException ex)
            {
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }
    }
}