using Cinema.BLL;
using Cinema.DAL;
using Cinema.DTOs;
using Moq;

namespace Cinema.Tests.UnitTests;

public class NguoiDungServiceTests
{
    private readonly Mock<INguoiDungRepository> _repoMock = new();
    private readonly NguoiDungService _service;

    public NguoiDungServiceTests()
    {
        _service = new NguoiDungService(_repoMock.Object);
    }

    [Fact]
    public async Task DangNhapAsync_ValidCredentials_ReturnsUserDto()
    {
        var request = new DangNhapRequest { Email = "admin@cinema.com", Password = "hash_admin" };
        var expected = new NguoiDungDto { Id = 1, Email = "admin@cinema.com", TenVaiTro = "Admin", IsActive = true };
        _repoMock.Setup(r => r.DangNhapAsync(request)).ReturnsAsync(expected);

        var user = await _service.DangNhapAsync(request);

        Assert.NotNull(user);
        Assert.Equal("Admin", user!.TenVaiTro);
    }

    [Fact]
    public async Task DangKyAsync_ValidRequest_CallsRepositoryAndReturnsSuccess()
    {
        var request = new DangKyRequest
        {
            FullName = "Nguyen Van A",
            Email = "nguyenvana@gmail.com",
            Password = "hash_user123",
            Phone = "0912345678"
        };
        _repoMock.Setup(r => r.DangKyAsync(request)).ReturnsAsync((true, "Đăng ký tài khoản thành công."));

        var (ok, message) = await _service.DangKyAsync(request);

        Assert.True(ok);
        Assert.Contains("thành công", message);
        _repoMock.Verify(r => r.DangKyAsync(request), Times.Once);
    }

    [Fact]
    public async Task DangKyAsync_InvalidEmailFormat_ReturnsFailureWithoutCallingRepo()
    {
        var request = new DangKyRequest
        {
            FullName = "Nguyen Van A",
            Email = "invalid-email",
            Password = "hash_user123"
        };

        var (ok, message) = await _service.DangKyAsync(request);

        Assert.False(ok);
        Assert.Contains("Email", message);
        _repoMock.Verify(r => r.DangKyAsync(It.IsAny<DangKyRequest>()), Times.Never);
    }

    [Fact]
    public async Task QuenMatKhauAsync_EmptyEmail_ReturnsNullWithoutCallingRepo()
    {
        var result = await _service.QuenMatKhauAsync(new QuenMatKhauRequest { Email = "   " });

        Assert.Null(result);
        _repoMock.Verify(r => r.TaoTokenDatLaiMatKhauAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task DatLaiMatKhauAsync_EmptyNewPassword_ReturnsFailureWithoutCallingRepo()
    {
        var request = new DatLaiMatKhauRequest { Token = "VALID_TOKEN", NewPassword = "" };

        var (ok, message) = await _service.DatLaiMatKhauAsync(request);

        Assert.False(ok);
        Assert.Contains("Mật khẩu mới", message);
        _repoMock.Verify(r => r.DatLaiMatKhauAsync(It.IsAny<DatLaiMatKhauRequest>()), Times.Never);
    }
}
