using Cinema.BLL;
using Cinema.DAL;
using Cinema.DTOs;
using Moq;

namespace Cinema.Tests.UnitTests;

public class PhimServiceTests
{
    private readonly Mock<IPhimRepository> _repoMock = new();
    private readonly PhimService _service;

    public PhimServiceTests()
    {
        _service = new PhimService(_repoMock.Object);
    }

    [Fact]
    public async Task LayDanhSachPhimAsync_InvalidPaging_NormalizesPageAndPageSize()
    {
        var request = new TimKiemPhimRequest { Page = 0, PageSize = 500 };
        var expected = new List<PhimDto>
        {
            new() { Id = 1, Title = "Dune 2", Genre = "Sci-Fi", Duration = 166, Status = "Showing" }
        };

        _repoMock.Setup(r => r.LayDanhSachPhimAsync(It.IsAny<TimKiemPhimRequest>()))
            .ReturnsAsync(expected);

        var result = (await _service.LayDanhSachPhimAsync(request)).ToList();

        Assert.Single(result);
        Assert.Equal(1, request.Page);
        Assert.Equal(10, request.PageSize);
        _repoMock.Verify(r => r.LayDanhSachPhimAsync(It.Is<TimKiemPhimRequest>(x => x.Page == 1 && x.PageSize == 10)), Times.Once);
    }

    [Fact]
    public async Task ThemPhimAsync_ValidRequest_ReturnsTrue()
    {
        var request = new PhimTaoMoiRequest { Title = "Interstellar", Genre = "Sci-Fi", Duration = 169 };
        _repoMock.Setup(r => r.ThemPhimAsync(request)).ReturnsAsync(true);

        var result = await _service.ThemPhimAsync(request);

        Assert.True(result);
        _repoMock.Verify(r => r.ThemPhimAsync(request), Times.Once);
    }

    [Fact]
    public async Task ThemPhimAsync_EmptyTitle_ThrowsException()
    {
        var request = new PhimTaoMoiRequest { Title = "   ", Duration = 120 };

        var ex = await Assert.ThrowsAsync<Exception>(() => _service.ThemPhimAsync(request));

        Assert.Contains("Tên phim", ex.Message);
        _repoMock.Verify(r => r.ThemPhimAsync(It.IsAny<PhimTaoMoiRequest>()), Times.Never);
    }

    [Fact]
    public async Task ThemPhimAsync_InvalidDuration_ThrowsException()
    {
        var request = new PhimTaoMoiRequest { Title = "Avatar", Duration = 0 };

        var ex = await Assert.ThrowsAsync<Exception>(() => _service.ThemPhimAsync(request));

        Assert.Contains("Thời lượng", ex.Message);
        _repoMock.Verify(r => r.ThemPhimAsync(It.IsAny<PhimTaoMoiRequest>()), Times.Never);
    }

    [Fact]
    public async Task SuaPhimAsync_InvalidId_ThrowsException()
    {
        var request = new PhimCapNhatRequest { Id = 0, Title = "Test", Duration = 100 };

        await Assert.ThrowsAsync<Exception>(() => _service.SuaPhimAsync(request));
        _repoMock.Verify(r => r.SuaPhimAsync(It.IsAny<PhimCapNhatRequest>()), Times.Never);
    }

    [Fact]
    public async Task XoaPhimAsync_InvalidId_ThrowsException()
    {
        await Assert.ThrowsAsync<Exception>(() => _service.XoaPhimAsync(-5));
        _repoMock.Verify(r => r.XoaPhimAsync(It.IsAny<int>()), Times.Never);
    }
}
