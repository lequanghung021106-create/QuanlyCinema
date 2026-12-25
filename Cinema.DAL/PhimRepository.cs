using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Cinema.DTOs;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Cinema.DAL
{
    public interface IPhimRepository
    {
        Task<IEnumerable<PhimDto>> LayDanhSachPhimAsync(TimKiemPhimRequest request);
        Task<bool> ThemPhimAsync(PhimTaoMoiRequest request);
        Task<bool> SuaPhimAsync(PhimCapNhatRequest request);
        Task<bool> XoaPhimAsync(int id);
    }

    public class PhimRepository : IPhimRepository
    {
        private readonly string _chuoiKetNoi;
        public PhimRepository(IConfiguration config) => _chuoiKetNoi = config.GetConnectionString("DefaultConnection")!;

        public async Task<IEnumerable<PhimDto>> LayDanhSachPhimAsync(TimKiemPhimRequest request)
        {
            using var connection = new SqlConnection(_chuoiKetNoi);
            var p = new DynamicParameters();
            p.Add("@Keyword", request.Keyword);
            p.Add("@Genre", request.Genre);
            p.Add("@Rating", request.Rating);
            p.Add("@SortBy", request.SortBy);
            p.Add("@SortDir", request.SortDir);
            p.Add("@Page", request.Page);
            p.Add("@PageSize", request.PageSize);

            return await connection.QueryAsync<PhimDto>("sp_SearchMovies", p, commandType: CommandType.StoredProcedure);
        }

        public async Task<bool> ThemPhimAsync(PhimTaoMoiRequest request)
        {
            using var connection = new SqlConnection(_chuoiKetNoi);
            string sql = @"
                INSERT INTO Phim (Title, Genre, Duration, Rating, Language, ReleaseDate, PosterUrl, Status) 
                VALUES (@Title, @Genre, @Duration, @Rating, @Language, @ReleaseDate, @PosterUrl, @Status)";
            return await connection.ExecuteAsync(sql, request) > 0;
        }

        public async Task<bool> SuaPhimAsync(PhimCapNhatRequest request)
        {
            using var connection = new SqlConnection(_chuoiKetNoi);
            string sql = @"
                UPDATE Phim 
                SET Title = @Title, Genre = @Genre, Duration = @Duration, Rating = @Rating, 
                    Language = @Language, ReleaseDate = @ReleaseDate, PosterUrl = @PosterUrl, 
                    Status = @Status, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND IsDeleted = 0";
            return await connection.ExecuteAsync(sql, request) > 0;
        }

        public async Task<bool> XoaPhimAsync(int id)
        {
            using var connection = new SqlConnection(_chuoiKetNoi);
            string sql = "UPDATE Phim SET IsDeleted = 1, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id";
            return await connection.ExecuteAsync(sql, new { Id = id }) > 0;
        }
    }
}