using System.Collections.Generic;
using System.Threading.Tasks;
using Cinema.DAL;
using Cinema.DTOs;

namespace Cinema.BLL
{
    public interface INguoiDungService
    {
        Task<NguoiDungDto?> DangNhapAsync(DangNhapRequest request);
        Task<(bool ThanhCong, string ThongBao)> DangKyAsync(DangKyRequest request);
        Task<QuenMatKhauResponse?> QuenMatKhauAsync(QuenMatKhauRequest request);
        Task<(bool ThanhCong, string ThongBao)> DatLaiMatKhauAsync(DatLaiMatKhauRequest request);
        Task<IEnumerable<NguoiDungDto>> LayDanhSachNguoiDungAsync(TimKiemNguoiDungRequest request);
        Task<bool> ThemNguoiDungAsync(NguoiDungTaoMoiRequest request);
        Task<bool> SuaNguoiDungAsync(NguoiDungCapNhatRequest request);
        Task<bool> XoaNguoiDungAsync(int id);
    }

    public class NguoiDungService : INguoiDungService
    {
        private readonly INguoiDungRepository _repo;
        public NguoiDungService(INguoiDungRepository repo) => _repo = repo;

        public Task<NguoiDungDto?> DangNhapAsync(DangNhapRequest request) => _repo.DangNhapAsync(request);

        public Task<(bool ThanhCong, string ThongBao)> DangKyAsync(DangKyRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.FullName))
                return Task.FromResult((false, "Họ tên không được để trống."));
            if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@') || !request.Email.Contains('.'))
                return Task.FromResult((false, "Email không đúng định dạng."));
            if (string.IsNullOrWhiteSpace(request.Password))
                return Task.FromResult((false, "Mật khẩu không được để trống."));

            return _repo.DangKyAsync(request);
        }

        public Task<QuenMatKhauResponse?> QuenMatKhauAsync(QuenMatKhauRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email))
                return Task.FromResult<QuenMatKhauResponse?>(null);

            return _repo.TaoTokenDatLaiMatKhauAsync(request.Email);
        }

        public Task<(bool ThanhCong, string ThongBao)> DatLaiMatKhauAsync(DatLaiMatKhauRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Token))
                return Task.FromResult((false, "Mã đặt lại mật khẩu không được để trống."));
            if (string.IsNullOrWhiteSpace(request.NewPassword))
                return Task.FromResult((false, "Mật khẩu mới không được để trống."));

            return _repo.DatLaiMatKhauAsync(request);
        }

        public Task<IEnumerable<NguoiDungDto>> LayDanhSachNguoiDungAsync(TimKiemNguoiDungRequest request) => _repo.LayDanhSachNguoiDungAsync(request);
        public Task<bool> ThemNguoiDungAsync(NguoiDungTaoMoiRequest request) => _repo.ThemNguoiDungAsync(request);
        public Task<bool> SuaNguoiDungAsync(NguoiDungCapNhatRequest request) => _repo.SuaNguoiDungAsync(request);
        public Task<bool> XoaNguoiDungAsync(int id) => _repo.XoaNguoiDungAsync(id);
    }
}