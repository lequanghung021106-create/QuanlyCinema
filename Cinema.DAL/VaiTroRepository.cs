using System.Collections.Generic;
using System.Threading.Tasks;
using Cinema.DTOs;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Cinema.DAL
{
    public interface IVaiTroRepository
    {
        Task<IEnumerable<VaiTroDto>> LayDanhSachVaiTroAsync();
    }

    public class VaiTroRepository : IVaiTroRepository
    {
        private readonly string _chuoiKetNoi;
        public VaiTroRepository(IConfiguration config) => _chuoiKetNoi = config.GetConnectionString("DefaultConnection")!;

        public async Task<IEnumerable<VaiTroDto>> LayDanhSachVaiTroAsync()
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            return await conn.QueryAsync<VaiTroDto>("SELECT Id, Name, Description FROM VaiTro WHERE IsDeleted = 0");
        }
    }
}