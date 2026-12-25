using Asp.Versioning;
using Cinema.BLL;
using Cinema.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace APICinema.Controllers
{
    [ApiVersion("1.0")]
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin,Manager")]
    public class BaoCaoController : ControllerBase
    {
        private readonly IBaoCaoService _baoCaoService;
        private readonly IMemoryCache _memoryCache;

        private const string RevenueByMovieCacheKey = "BaoCao_RevenueByMovie";
        private const string RevenueByShowtimeCacheKey = "BaoCao_RevenueByShowtime";

        public BaoCaoController(IBaoCaoService baoCaoService, IMemoryCache memoryCache)
        {
            _baoCaoService = baoCaoService;
            _memoryCache = memoryCache;
        }

        [HttpGet("revenue-by-movie")]
        public async Task<IActionResult> GetRevenueByMovie()
        {
            try
            {
                if (_memoryCache.TryGetValue(RevenueByMovieCacheKey, out List<BaoCaoDoanhThuDto>? cached) && cached != null)
                {
                    return Ok(cached);
                }

                var result = (await _baoCaoService.LayBaoCaoDoanhThuAsync()).ToList();
                _memoryCache.Set(RevenueByMovieCacheKey, result, TimeSpan.FromSeconds(60));
                return Ok(result);
            }
            catch (SqlException ex)
            {
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpGet("by-showtime")]
        public async Task<IActionResult> GetRevenueByShowtime()
        {
            try
            {
                if (_memoryCache.TryGetValue(RevenueByShowtimeCacheKey, out List<BaoCaoSuatChieuDto>? cached) && cached != null)
                {
                    return Ok(cached);
                }

                var result = (await _baoCaoService.LayBaoCaoDoanhThuTheoSuatChieuAsync()).ToList();
                _memoryCache.Set(RevenueByShowtimeCacheKey, result, TimeSpan.FromSeconds(60));
                return Ok(result);
            }
            catch (SqlException ex)
            {
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpGet("export-excel")]
        public async Task<IActionResult> ExportRevenueExcel()
        {
            try
            {
                var excelBytes = await _baoCaoService.XuatBaoCaoExcelAsync();
                return File(
                    excelBytes,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"BaoCaoDoanhThu_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
            }
            catch (SqlException ex)
            {
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }
    }
}