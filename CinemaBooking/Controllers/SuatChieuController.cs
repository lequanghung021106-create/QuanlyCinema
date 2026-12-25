using Asp.Versioning;
using Cinema.BLL;
using Cinema.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System;
using System.Threading.Tasks;

namespace APICinema.Controllers
{
    [ApiVersion("1.0")]
    [Route("api/[controller]")]
    [ApiController]
    public class SuatChieuController : ControllerBase
    {
        private readonly ISuatChieuService _suatChieuService;

        public SuatChieuController(ISuatChieuService suatChieuService)
        {
            _suatChieuService = suatChieuService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetShowtimes([FromQuery] int? movieId)
        {
            try
            {
                var result = await _suatChieuService.LayDanhSachSuatChieuAsync(movieId);
                return Ok(result);
            }
            catch (SqlException ex)
            {
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpGet("{id}/seat-map")]
        [AllowAnonymous]
        public async Task<IActionResult> GetSeatMap(int id)
        {
            try
            {
                var result = await _suatChieuService.LaySoDoGheAsync(id);
                return Ok(result);
            }
            catch (SqlException ex)
            {
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<IActionResult> Create([FromBody] SuatChieuTaoMoiRequest request)
        {
            try
            {
                var result = await _suatChieuService.ThemSuatChieuAsync(request);
                return result ? Ok("Thêm suất chiếu thành công.") : BadRequest("Thêm thất bại.");
            }
            catch (SqlException ex)
            {
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<IActionResult> Update(int id, [FromBody] SuatChieuCapNhatRequest request)
        {
            try
            {
                request.Id = id;
                var result = await _suatChieuService.SuaSuatChieuAsync(request);
                return result ? Ok("Cập nhật suất chiếu thành công.") : BadRequest("Cập nhật thất bại.");
            }
            catch (SqlException ex)
            {
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var result = await _suatChieuService.XoaSuatChieuAsync(id);
                return result ? Ok("Hủy suất chiếu thành công.") : BadRequest("Hủy thất bại.");
            }
            catch (SqlException ex)
            {
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }
    }
}