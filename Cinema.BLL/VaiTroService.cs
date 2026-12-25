using System.Collections.Generic;
using System.Threading.Tasks;
using Cinema.DAL;
using Cinema.DTOs;

namespace Cinema.BLL
{
    public interface IVaiTroService
    {
        Task<IEnumerable<VaiTroDto>> LayDanhSachVaiTroAsync();
    }

    public class VaiTroService : IVaiTroService
    {
        private readonly IVaiTroRepository _repo;
        public VaiTroService(IVaiTroRepository repo) => _repo = repo;

        public Task<IEnumerable<VaiTroDto>> LayDanhSachVaiTroAsync() => _repo.LayDanhSachVaiTroAsync();
    }
}