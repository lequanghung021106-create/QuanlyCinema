using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Cinema.DTOs;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Cinema.DAL
{
    public interface INguoiDungRepository
    {
        Task<NguoiDungDto?> DangNhapAsync(DangNhapRequest request);
        Task<(bool ThanhCong, string ThongBao)> DangKyAsync(DangKyRequest request);
        Task<QuenMatKhauResponse?> TaoTokenDatLaiMatKhauAsync(string email);
        Task<(bool ThanhCong, string ThongBao)> DatLaiMatKhauAsync(DatLaiMatKhauRequest request);
        Task<IEnumerable<NguoiDungDto>> LayDanhSachNguoiDungAsync(TimKiemNguoiDungRequest request);
        Task<bool> ThemNguoiDungAsync(NguoiDungTaoMoiRequest request);
        Task<bool> SuaNguoiDungAsync(NguoiDungCapNhatRequest request);
        Task<bool> XoaNguoiDungAsync(int id);
    }

    public class NguoiDungRepository : INguoiDungRepository
    {
        private readonly string _chuoiKetNoi;
        public NguoiDungRepository(IConfiguration config) => _chuoiKetNoi = config.GetConnectionString("DefaultConnection")!;

        public async Task<NguoiDungDto?> DangNhapAsync(DangNhapRequest request)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            string sql = @"
                SELECT u.Id, u.FullName, u.Email, u.Phone, u.RoleId, r.Name AS TenVaiTro, u.IsActive
                FROM NguoiDung u
                INNER JOIN VaiTro r ON u.RoleId = r.Id
                WHERE u.Email = @Email AND u.PasswordHash = @Password AND u.IsDeleted = 0 AND u.IsActive = 1";
            return await conn.QueryFirstOrDefaultAsync<NguoiDungDto>(sql, request);
        }

        public async Task<(bool ThanhCong, string ThongBao)> DangKyAsync(DangKyRequest request)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            const string sql = @"
                SET XACT_ABORT ON;
                BEGIN TRY
                    BEGIN TRAN;

                    IF EXISTS (SELECT 1 FROM NguoiDung WITH (UPDLOCK, HOLDLOCK) WHERE Email = @Email AND IsDeleted = 0)
                    BEGIN
                        ROLLBACK TRAN;
                        SELECT CAST(0 AS BIT) AS ThanhCong, N'Email đã tồn tại trong hệ thống.' AS ThongBao;
                        RETURN;
                    END

                    INSERT INTO NguoiDung (FullName, Email, PasswordHash, Phone, RoleId, IsActive, IsDeleted)
                    VALUES (@FullName, @Email, @Password, @Phone, 4, 1, 0);

                    DECLARE @NewUserId INT = CAST(SCOPE_IDENTITY() AS INT);
                    INSERT INTO NguoiDungVaiTro (UserId, RoleId) VALUES (@NewUserId, 4);

                    COMMIT TRAN;
                    SELECT CAST(1 AS BIT) AS ThanhCong, N'Đăng ký tài khoản thành công.' AS ThongBao;
                END TRY
                BEGIN CATCH
                    IF @@TRANCOUNT > 0 ROLLBACK TRAN;
                    THROW;
                END CATCH;";

            var res = await conn.QueryFirstOrDefaultAsync<KetQuaSqlRow>(sql, new
            {
                FullName = request.FullName.Trim(),
                Email = request.Email.Trim(),
                request.Password,
                Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim()
            });
            return res == null ? (false, "Đăng ký tài khoản thất bại.") : (res.ThanhCong, res.ThongBao);
        }

        public async Task<QuenMatKhauResponse?> TaoTokenDatLaiMatKhauAsync(string email)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            const string findUserSql = @"
                SELECT Id FROM NguoiDung
                WHERE Email = @Email AND IsDeleted = 0 AND IsActive = 1";

            var userId = await conn.QueryFirstOrDefaultAsync<int?>(findUserSql, new { Email = email.Trim() });
            if (userId == null) return null;

            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
            const string insertTokenSql = @"
                DECLARE @ExpiresAt DATETIME2(0) = DATEADD(MINUTE, 15, SYSUTCDATETIME());
                INSERT INTO TokenDatLaiMatKhau (UserId, Token, ExpiresAt)
                VALUES (@UserId, @Token, @ExpiresAt);
                SELECT @Token AS Token, @ExpiresAt AS ExpiresAt;";

            var created = await conn.QueryFirstAsync<TokenCreatedRow>(
                insertTokenSql, new { UserId = userId.Value, Token = token });

            return new QuenMatKhauResponse
            {
                Message = "Tạo mã đặt lại mật khẩu thành công. Mã có hiệu lực trong 15 phút.",
                Token = created.Token,
                ExpiresAt = created.ExpiresAt
            };
        }

        public async Task<(bool ThanhCong, string ThongBao)> DatLaiMatKhauAsync(DatLaiMatKhauRequest request)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            const string sql = @"
                SET XACT_ABORT ON;
                BEGIN TRY
                    BEGIN TRAN;

                    DECLARE @TokenId BIGINT, @UserId INT, @ExpiresAt DATETIME2(0), @UsedAt DATETIME2(0);

                    SELECT @TokenId = t.Id, @UserId = t.UserId, @ExpiresAt = t.ExpiresAt, @UsedAt = t.UsedAt
                    FROM TokenDatLaiMatKhau t WITH (UPDLOCK, ROWLOCK)
                    INNER JOIN NguoiDung u ON u.Id = t.UserId AND u.IsDeleted = 0 AND u.IsActive = 1
                    WHERE t.Token = @Token;

                    IF @TokenId IS NULL
                    BEGIN
                        ROLLBACK TRAN;
                        SELECT CAST(0 AS BIT) AS ThanhCong, N'Mã đặt lại mật khẩu không hợp lệ.' AS ThongBao;
                        RETURN;
                    END

                    IF @UsedAt IS NOT NULL
                    BEGIN
                        ROLLBACK TRAN;
                        SELECT CAST(0 AS BIT) AS ThanhCong, N'Mã đặt lại mật khẩu đã được sử dụng.' AS ThongBao;
                        RETURN;
                    END

                    IF @ExpiresAt <= SYSUTCDATETIME()
                    BEGIN
                        ROLLBACK TRAN;
                        SELECT CAST(0 AS BIT) AS ThanhCong, N'Mã đặt lại mật khẩu đã hết hạn.' AS ThongBao;
                        RETURN;
                    END

                    UPDATE NguoiDung
                    SET PasswordHash = @NewPassword, UpdatedAt = SYSUTCDATETIME()
                    WHERE Id = @UserId AND IsDeleted = 0;

                    UPDATE TokenDatLaiMatKhau
                    SET UsedAt = SYSUTCDATETIME()
                    WHERE Id = @TokenId;

                    COMMIT TRAN;
                    SELECT CAST(1 AS BIT) AS ThanhCong, N'Đặt lại mật khẩu thành công.' AS ThongBao;
                END TRY
                BEGIN CATCH
                    IF @@TRANCOUNT > 0 ROLLBACK TRAN;
                    THROW;
                END CATCH;";

            var res = await conn.QueryFirstOrDefaultAsync<KetQuaSqlRow>(sql, new
            {
                Token = request.Token.Trim(),
                request.NewPassword
            });
            return res == null ? (false, "Không thể đặt lại mật khẩu.") : (res.ThanhCong, res.ThongBao);
        }

        private sealed class KetQuaSqlRow
        {
            public bool ThanhCong { get; set; }
            public string ThongBao { get; set; } = string.Empty;
        }

        private sealed class TokenCreatedRow
        {
            public string Token { get; set; } = string.Empty;
            public DateTime ExpiresAt { get; set; }
        }

        public async Task<IEnumerable<NguoiDungDto>> LayDanhSachNguoiDungAsync(TimKiemNguoiDungRequest request)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            string sql = @"
                SELECT u.Id, u.FullName, u.Email, u.Phone, u.RoleId, r.Name AS TenVaiTro, u.IsActive
                FROM NguoiDung u
                INNER JOIN VaiTro r ON u.RoleId = r.Id
                WHERE u.IsDeleted = 0
                  AND (@Keyword IS NULL OR u.FullName LIKE '%' + @Keyword + '%' OR u.Email LIKE '%' + @Keyword + '%')
                  AND (@RoleId IS NULL OR u.RoleId = @RoleId)
                ORDER BY u.Id DESC
                OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY";
            return await conn.QueryAsync<NguoiDungDto>(sql, request);
        }

        public async Task<bool> ThemNguoiDungAsync(NguoiDungTaoMoiRequest request)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            string sql = @"
                INSERT INTO NguoiDung (FullName, Email, PasswordHash, Phone, RoleId, IsActive, IsDeleted)
                VALUES (@FullName, @Email, @Password, @Phone, @RoleId, 1, 0)";
            return await conn.ExecuteAsync(sql, request) > 0;
        }

        public async Task<bool> SuaNguoiDungAsync(NguoiDungCapNhatRequest request)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            string sql = @"
                UPDATE NguoiDung
                SET FullName = @FullName, Phone = @Phone, RoleId = @RoleId, IsActive = @IsActive, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND IsDeleted = 0";
            return await conn.ExecuteAsync(sql, request) > 0;
        }

        public async Task<bool> XoaNguoiDungAsync(int id)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            string sql = "UPDATE NguoiDung SET IsDeleted = 1, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id";
            return await conn.ExecuteAsync(sql, new { Id = id }) > 0;
        }
    }
}