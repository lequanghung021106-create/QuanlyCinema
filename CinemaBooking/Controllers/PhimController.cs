using Asp.Versioning;
using Cinema.BLL;
using Cinema.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace APICinema.Controllers
{
    [ApiVersion("1.0")]
    [Route("api/[controller]")]
    [ApiController]
    public class PhimController : ControllerBase
    {
        private readonly IPhimService _phimService;
        private readonly IConnectionMultiplexer _redis;
        private readonly IMemoryCache _memoryCache;

        private static readonly object _cacheLock = new();
        private static CancellationTokenSource _moviesCacheResetTokenSource = new();
        private static long _moviesCacheVersion = 1;

        public PhimController(
            IPhimService phimService,
            IConnectionMultiplexer redis,
            IMemoryCache memoryCache)
        {
            _phimService = phimService;
            _redis = redis;
            _memoryCache = memoryCache;
        }

        private static (CancellationToken Token, long Version) GetMoviesCacheContext()
        {
            lock (_cacheLock)
            {
                return (_moviesCacheResetTokenSource.Token, _moviesCacheVersion);
            }
        }

        private static void InvalidateMoviesCache()
        {
            lock (_cacheLock)
            {
                _moviesCacheResetTokenSource.Cancel();
                _moviesCacheResetTokenSource.Dispose();
                _moviesCacheResetTokenSource = new CancellationTokenSource();
                _moviesCacheVersion++;
            }
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetMovies([FromQuery] TimKiemPhimRequest request)
        {
            try
            {
                var (cacheToken, version) = GetMoviesCacheContext();
                string cacheKey = $"Movies_v{version}_{request.Keyword}_{request.Genre}_{request.Rating}_{request.SortBy}_{request.SortDir}_{request.Page}_{request.PageSize}";

                // 1. Kiểm tra MemoryCache (60 giây)
                if (_memoryCache.TryGetValue(cacheKey, out IEnumerable<PhimDto>? memCached) && memCached != null)
                {
                    return Ok(memCached);
                }

                // 2. Kiểm tra Cache Redis (nếu Redis đang chạy)
                if (_redis != null && _redis.IsConnected)
                {
                    var db = _redis.GetDatabase();
                    var cached = await db.StringGetAsync(cacheKey);
                    if (!cached.IsNullOrEmpty)
                    {
                        var cachedData = JsonSerializer.Deserialize<List<PhimDto>>(cached.ToString());
                        if (cachedData != null)
                        {
                            var memOptions = new MemoryCacheEntryOptions()
                                .SetAbsoluteExpiration(TimeSpan.FromSeconds(60))
                                .AddExpirationToken(new CancellationChangeToken(cacheToken));
                            _memoryCache.Set(cacheKey, cachedData, memOptions);
                            return Ok(cachedData);
                        }
                    }
                }

                // 3. Truy vấn từ Database qua BLL -> DAL
                var data = (await _phimService.LayDanhSachPhimAsync(request)).ToList();

                // 4. Lưu vào MemoryCache (60 giây) kèm token tự động xóa khi thay đổi phim
                var options = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromSeconds(60))
                    .AddExpirationToken(new CancellationChangeToken(cacheToken));
                _memoryCache.Set(cacheKey, data, options);

                // 5. Lưu vào Cache Redis trong 60 giây (nếu Redis đang chạy)
                if (_redis != null && _redis.IsConnected)
                {
                    var db = _redis.GetDatabase();
                    await db.StringSetAsync(cacheKey, JsonSerializer.Serialize(data), TimeSpan.FromSeconds(60));
                }

                return Ok(data);
            }
            catch (SqlException ex)
            {
                return BadRequest(SqlExceptionHelper.FormatMessage(ex));
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<IActionResult> CreateMovie([FromBody] PhimTaoMoiRequest request)
        {
            try
            {
                var result = await _phimService.ThemPhimAsync(request);
                if (result) InvalidateMoviesCache();
                return result ? Ok("Thêm phim thành công.") : BadRequest("Thêm phim thất bại.");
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
        public async Task<IActionResult> UpdateMovie(int id, [FromBody] PhimCapNhatRequest request)
        {
            try
            {
                request.Id = id;
                var result = await _phimService.SuaPhimAsync(request);
                if (result) InvalidateMoviesCache();
                return result ? Ok("Cập nhật phim thành công.") : BadRequest("Cập nhật thất bại.");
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

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteMovie(int id)
        {
            try
            {
                var result = await _phimService.XoaPhimAsync(id);
                if (result) InvalidateMoviesCache();
                return result ? Ok("Xóa phim thành công.") : BadRequest("Xóa thất bại.");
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
    }
}