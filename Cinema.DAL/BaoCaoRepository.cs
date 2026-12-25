using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Cinema.DTOs;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Cinema.DAL
{
    public interface IBaoCaoRepository
    {
        Task<IEnumerable<BaoCaoDoanhThuDto>> LayBaoCaoDoanhThuAsync();
        Task<IEnumerable<BaoCaoSuatChieuDto>> LayBaoCaoDoanhThuTheoSuatChieuAsync();
    }

    public class BaoCaoRepository : IBaoCaoRepository
    {
        private readonly string _chuoiKetNoi;
        public BaoCaoRepository(IConfiguration config) => _chuoiKetNoi = config.GetConnectionString("DefaultConnection")!;

        public async Task<IEnumerable<BaoCaoDoanhThuDto>> LayBaoCaoDoanhThuAsync()
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            return await conn.QueryAsync<BaoCaoDoanhThuDto>("sp_ReportRevenueByMovie", commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<BaoCaoSuatChieuDto>> LayBaoCaoDoanhThuTheoSuatChieuAsync()
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            const string sql = @"
                SELECT ShowtimeId, MovieTitle, Auditorium, StartTime, BasePrice,
                       TotalTicketsSold, TotalRevenue, Capacity
                FROM vw_RevenueByShowtime
                ORDER BY StartTime DESC, ShowtimeId ASC";
            return await conn.QueryAsync<BaoCaoSuatChieuDto>(sql);
        }
    }
}