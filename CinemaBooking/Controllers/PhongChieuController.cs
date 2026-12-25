using Asp.Versioning;
using Cinema.BLL;
using Cinema.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Threading.Tasks;

namespace APICinema.Controllers
{
    [ApiVersion("1.0")]
    [Route("api/[controller]")]
    [ApiController]
    public class PhongChieuController : ControllerBase
    {
        private readonly IPhongChieuService _phongChieuService;

        public PhongChieuController(IPhongChieuService phongChieuService)
        {
            _phongChieuService = phongChieuService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var result = await _phongChieuService.LayDanhSachPhongChieuAsync();
                return Ok(result);
            }
            catch (SqlException ex)
            {
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<IActionResult> Create([FromBody] PhongChieuTaoMoiRequest request)
        {
            try
            {
                var result = await _phongChieuService.ThemPhongChieuAsync(request);
                return result ? Ok("Thêm phòng chiếu thành công.") : BadRequest("Thêm thất bại.");
            }
            catch (SqlException ex)
            {
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<IActionResult> Update(int id, [FromBody] PhongChieuCapNhatRequest request)
        {
            try
            {
                request.Id = id;
                var result = await _phongChieuService.SuaPhongChieuAsync(request);
                return result ? Ok("Cập nhật phòng chiếu thành công.") : BadRequest("Cập nhật thất bại.");
            }
            catch (SqlException ex)
            {
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var result = await _phongChieuService.XoaPhongChieuAsync(id);
                return result ? Ok("Xóa phòng chiếu thành công.") : BadRequest("Xóa thất bại.");
            }
            catch (SqlException ex)
            {
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }
    }
}