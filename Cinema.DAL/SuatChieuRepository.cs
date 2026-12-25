using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Cinema.DTOs;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Cinema.DAL
{
    public interface ISuatChieuRepository
    {
        Task<IEnumerable<SuatChieuDto>> LayDanhSachSuatChieuAsync(int? movieId);
        Task<IEnumerable<SoDoGheDto>> LaySoDoGheAsync(int showtimeId);
        Task<bool> ThemSuatChieuAsync(SuatChieuTaoMoiRequest request);
        Task<bool> SuaSuatChieuAsync(SuatChieuCapNhatRequest request);
        Task<bool> XoaSuatChieuAsync(int id);
    }

    public class SuatChieuRepository : ISuatChieuRepository
    {
        private readonly string _chuoiKetNoi;
        public SuatChieuRepository(IConfiguration config) => _chuoiKetNoi = config.GetConnectionString("DefaultConnection")!;

        public async Task<IEnumerable<SuatChieuDto>> LayDanhSachSuatChieuAsync(int? movieId)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            string sql = @"
                SELECT s.Id, s.MovieId, p.Title AS MovieTitle, s.AuditoriumId, pc.Name AS AuditoriumName,
                       s.StartTime, s.EndTime, s.BasePrice, s.Status
                FROM SuatChieu s
                INNER JOIN Phim p ON s.MovieId = p.Id
                INNER JOIN PhongChieu pc ON s.AuditoriumId = pc.Id
                WHERE s.IsDeleted = 0 AND (@MovieId IS NULL OR s.MovieId = @MovieId)
                ORDER BY s.StartTime ASC";
            return await conn.QueryAsync<SuatChieuDto>(sql, new { MovieId = movieId });
        }

        public async Task<IEnumerable<SoDoGheDto>> LaySoDoGheAsync(int showtimeId)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            return await conn.QueryAsync<SoDoGheDto>(
                "sp_GetSeatMapWithDynamicPricing",
                new { ShowtimeId = showtimeId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<bool> ThemSuatChieuAsync(SuatChieuTaoMoiRequest request)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            string sql = @"
                INSERT INTO SuatChieu (MovieId, AuditoriumId, StartTime, EndTime, BasePrice, Status, IsDeleted)
                VALUES (@MovieId, @AuditoriumId, @StartTime, @EndTime, @BasePrice, 'Scheduled', 0)";
            return await conn.ExecuteAsync(sql, request) > 0;
        }

        public async Task<bool> SuaSuatChieuAsync(SuatChieuCapNhatRequest request)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            string sql = @"
                UPDATE SuatChieu
                SET MovieId = @MovieId, AuditoriumId = @AuditoriumId, StartTime = @StartTime, 
                    EndTime = @EndTime, BasePrice = @BasePrice, Status = @Status, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND IsDeleted = 0";
            return await conn.ExecuteAsync(sql, request) > 0;
        }

        public async Task<bool> XoaSuatChieuAsync(int id)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            string sql = "UPDATE SuatChieu SET IsDeleted = 1, Status = 'Cancelled', UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id";
            return await conn.ExecuteAsync(sql, new { Id = id }) > 0;
        }
    }
}