using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cinema.DAL;
using Cinema.DTOs;

namespace Cinema.BLL
{
    public interface IPhimService
    {
        Task<IEnumerable<PhimDto>> LayDanhSachPhimAsync(TimKiemPhimRequest request);
        Task<bool> ThemPhimAsync(PhimTaoMoiRequest request);
        Task<bool> SuaPhimAsync(PhimCapNhatRequest request);
        Task<bool> XoaPhimAsync(int id);
    }

    public class PhimService : IPhimService
    {
        private readonly IPhimRepository _phimRepo;
        public PhimService(IPhimRepository phimRepo) => _phimRepo = phimRepo;

        public async Task<IEnumerable<PhimDto>> LayDanhSachPhimAsync(TimKiemPhimRequest request)
        {
            if (request.Page < 1) request.Page = 1;
            if (request.PageSize <= 0 || request.PageSize > 100) request.PageSize = 10;
            return await _phimRepo.LayDanhSachPhimAsync(request);
        }

        public async Task<bool> ThemPhimAsync(PhimTaoMoiRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Title)) throw new Exception("Tên phim không được để trống.");
            if (request.Duration <= 0) throw new Exception("Thời lượng phim phải lớn hơn 0.");
            return await _phimRepo.ThemPhimAsync(request);
        }

        public async Task<bool> SuaPhimAsync(PhimCapNhatRequest request)
        {
            if (request.Id <= 0) throw new Exception("Mã phim không hợp lệ.");
            return await _phimRepo.SuaPhimAsync(request);
        }

        public async Task<bool> XoaPhimAsync(int id)
        {
            if (id <= 0) throw new Exception("Mã phim không hợp lệ.");
            return await _phimRepo.XoaPhimAsync(id);
        }
    }
}