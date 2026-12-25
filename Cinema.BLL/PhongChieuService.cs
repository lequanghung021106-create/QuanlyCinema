using System.Collections.Generic;
using System.Threading.Tasks;
using Cinema.DAL;
using Cinema.DTOs;

namespace Cinema.BLL
{
    public interface IPhongChieuService
    {
        Task<IEnumerable<PhongChieuDto>> LayDanhSachPhongChieuAsync();
        Task<bool> ThemPhongChieuAsync(PhongChieuTaoMoiRequest request);
        Task<bool> SuaPhongChieuAsync(PhongChieuCapNhatRequest request);
        Task<bool> XoaPhongChieuAsync(int id);
    }

    public class PhongChieuService : IPhongChieuService
    {
        private readonly IPhongChieuRepository _repo;
        public PhongChieuService(IPhongChieuRepository repo) => _repo = repo;

        public Task<IEnumerable<PhongChieuDto>> LayDanhSachPhongChieuAsync() => _repo.LayDanhSachPhongChieuAsync();
        public Task<bool> ThemPhongChieuAsync(PhongChieuTaoMoiRequest request) => _repo.ThemPhongChieuAsync(request);
        public Task<bool> SuaPhongChieuAsync(PhongChieuCapNhatRequest request) => _repo.SuaPhongChieuAsync(request);
        public Task<bool> XoaPhongChieuAsync(int id) => _repo.XoaPhongChieuAsync(id);
    }
}