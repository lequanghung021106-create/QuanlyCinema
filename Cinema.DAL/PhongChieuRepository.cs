using System.Collections.Generic;
using System.Threading.Tasks;
using Cinema.DTOs;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Cinema.DAL
{
    public interface IPhongChieuRepository
    {
        Task<IEnumerable<PhongChieuDto>> LayDanhSachPhongChieuAsync();
        Task<bool> ThemPhongChieuAsync(PhongChieuTaoMoiRequest request);
        Task<bool> SuaPhongChieuAsync(PhongChieuCapNhatRequest request);
        Task<bool> XoaPhongChieuAsync(int id);
    }

    public class PhongChieuRepository : IPhongChieuRepository
    {
        private readonly string _chuoiKetNoi;
        public PhongChieuRepository(IConfiguration config) => _chuoiKetNoi = config.GetConnectionString("DefaultConnection")!;

        public async Task<IEnumerable<PhongChieuDto>> LayDanhSachPhongChieuAsync()
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            return await conn.QueryAsync<PhongChieuDto>("SELECT Id, Name, TotalSeats, Status FROM PhongChieu WHERE IsDeleted = 0");
        }

        public async Task<bool> ThemPhongChieuAsync(PhongChieuTaoMoiRequest request)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            string sql = "INSERT INTO PhongChieu (Name, TotalSeats, Status, IsDeleted) VALUES (@Name, @TotalSeats, @Status, 0)";
            return await conn.ExecuteAsync(sql, request) > 0;
        }

        public async Task<bool> SuaPhongChieuAsync(PhongChieuCapNhatRequest request)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            string sql = @"
                UPDATE PhongChieu 
                SET Name = @Name, TotalSeats = @TotalSeats, Status = @Status, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND IsDeleted = 0";
            return await conn.ExecuteAsync(sql, request) > 0;
        }

        public async Task<bool> XoaPhongChieuAsync(int id)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            string sql = "UPDATE PhongChieu SET IsDeleted = 1, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id";
            return await conn.ExecuteAsync(sql, new { Id = id }) > 0;
        }
    }
}