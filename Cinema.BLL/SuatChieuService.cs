using System.Collections.Generic;
using System.Threading.Tasks;
using Cinema.DAL;
using Cinema.DTOs;

namespace Cinema.BLL
{
    public interface ISuatChieuService
    {
        Task<IEnumerable<SuatChieuDto>> LayDanhSachSuatChieuAsync(int? movieId);
        Task<IEnumerable<SoDoGheDto>> LaySoDoGheAsync(int showtimeId);
        Task<bool> ThemSuatChieuAsync(SuatChieuTaoMoiRequest request);
        Task<bool> SuaSuatChieuAsync(SuatChieuCapNhatRequest request);
        Task<bool> XoaSuatChieuAsync(int id);
    }

    public class SuatChieuService : ISuatChieuService
    {
        private readonly ISuatChieuRepository _repo;
        public SuatChieuService(ISuatChieuRepository repo) => _repo = repo;

        public Task<IEnumerable<SuatChieuDto>> LayDanhSachSuatChieuAsync(int? movieId) => _repo.LayDanhSachSuatChieuAsync(movieId);
        public Task<IEnumerable<SoDoGheDto>> LaySoDoGheAsync(int showtimeId) => _repo.LaySoDoGheAsync(showtimeId);
        public Task<bool> ThemSuatChieuAsync(SuatChieuTaoMoiRequest request) => _repo.ThemSuatChieuAsync(request);
        public Task<bool> SuaSuatChieuAsync(SuatChieuCapNhatRequest request) => _repo.SuaSuatChieuAsync(request);
        public Task<bool> XoaSuatChieuAsync(int id) => _repo.XoaSuatChieuAsync(id);
    }
}