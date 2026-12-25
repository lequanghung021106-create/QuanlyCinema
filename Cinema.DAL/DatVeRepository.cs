using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Cinema.DTOs;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Cinema.DAL
{
    public interface IDatVeRepository
    {
        Task<KetQuaGiuGhe> GiuGheAsync(GiuGheRequest request);
        Task<dynamic?> HoanVeAsync(HoanVeRequest request);
        Task<bool> DoiGheAsync(DoiGheRequest request);
    }

    public class DatVeRepository : IDatVeRepository
    {
        private readonly string _chuoiKetNoi;
        public DatVeRepository(IConfiguration config) => _chuoiKetNoi = config.GetConnectionString("DefaultConnection")!;

        public async Task<KetQuaGiuGhe> GiuGheAsync(GiuGheRequest request)
        {
            if (request.SeatIds == null || !request.SeatIds.Any())
                return new KetQuaGiuGhe { ThanhCong = false, ThongBao = "Chưa chọn ghế." };

            var distinctSeatIds = request.SeatIds.Distinct().ToList();

            using var conn = new SqlConnection(_chuoiKetNoi);
            const string sql = @"
                SET XACT_ABORT ON;
                EXEC sp_ReleaseExpiredHolds;

                DECLARE @ResId  UNIQUEIDENTIFIER = NEWID(),
                        @Exp    DATETIME2(0)     = DATEADD(MINUTE, 10, SYSUTCDATETIME()),
                        @Total  DECIMAL(18,2),
                        @AudId  INT,
                        @Status VARCHAR(20);

                BEGIN TRY
                    BEGIN TRAN;

                    IF NOT EXISTS (SELECT 1 FROM NguoiDung WHERE Id = @UserId AND IsDeleted = 0 AND IsActive = 1)
                    BEGIN
                        ROLLBACK TRAN;
                        SELECT CAST(0 AS BIT) AS ThanhCong, N'Người dùng không hợp lệ hoặc đã bị khóa!' AS ThongBao;
                        RETURN;
                    END

                    SELECT @AudId = AuditoriumId, @Status = [Status]
                    FROM SuatChieu
                    WHERE Id = @ShowtimeId AND IsDeleted = 0;

                    IF @AudId IS NULL
                    BEGIN
                        ROLLBACK TRAN;
                        SELECT CAST(0 AS BIT) AS ThanhCong, N'Suất chiếu không tồn tại!' AS ThongBao;
                        RETURN;
                    END

                    IF @Status NOT IN ('Open', 'Scheduled')
                    BEGIN
                        ROLLBACK TRAN;
                        SELECT CAST(0 AS BIT) AS ThanhCong, N'Suất chiếu đã đóng hoặc bị huỷ!' AS ThongBao;
                        RETURN;
                    END

                    IF (SELECT COUNT(*) FROM Ghe WHERE Id IN @SeatIds AND AuditoriumId = @AudId AND IsActive = 1) <> @SeatCount
                    BEGIN
                        ROLLBACK TRAN;
                        SELECT CAST(0 AS BIT) AS ThanhCong, N'Ghế không hợp lệ hoặc không thuộc phòng chiếu của suất này!' AS ThongBao;
                        RETURN;
                    END

                    IF EXISTS (
                        SELECT 1
                        FROM Ve WITH (UPDLOCK, HOLDLOCK)
                        WHERE ShowtimeId = @ShowtimeId
                          AND SeatId IN @SeatIds
                          AND IsDeleted = 0
                          AND [Status] IN ('Holding', 'Paid', 'CheckedIn')
                    )
                    BEGIN
                        ROLLBACK TRAN;
                        SELECT CAST(0 AS BIT) AS ThanhCong, N'Ghế đã có người đặt!' AS ThongBao;
                        RETURN;
                    END

                    SELECT @Total = ISNULL(SUM(dbo.fn_TicketPrice(@ShowtimeId, Id)), 0)
                    FROM Ghe
                    WHERE Id IN @SeatIds;

                    INSERT INTO DonDatVe (Id, Code, UserId, ExpiresAt, TotalAmount, [Status])
                    VALUES (@ResId, 'RES' + RIGHT(REPLACE(CONVERT(VARCHAR(36), @ResId), '-', ''), 10), @UserId, @Exp, @Total, 'Pending');

                    INSERT INTO Ve (ReservationId, ShowtimeId, SeatId, Price, HoldExpiresAt, [Status])
                    SELECT @ResId, @ShowtimeId, Id, dbo.fn_TicketPrice(@ShowtimeId, Id), @Exp, 'Holding'
                    FROM Ghe
                    WHERE Id IN @SeatIds;

                    COMMIT TRAN;

                    SELECT CAST(1 AS BIT) AS ThanhCong,
                           N'Giữ ghế thành công!' AS ThongBao,
                           @ResId AS ReservationId,
                           @ResId AS DonDatVeId,
                           @Total AS TotalAmount,
                           @Total AS TongTien,
                           @Exp   AS ExpiresAt;
                END TRY
                BEGIN CATCH
                    IF @@TRANCOUNT > 0 ROLLBACK TRAN;
                    THROW;
                END CATCH;";

            var res = await conn.QueryFirstOrDefaultAsync<KetQuaGiuGhe>(sql, new
            {
                request.UserId,
                request.ShowtimeId,
                SeatIds = distinctSeatIds,
                SeatCount = distinctSeatIds.Count
            });
            return res ?? new KetQuaGiuGhe { ThanhCong = false, ThongBao = "Không thể giữ ghế." };
        }

        public async Task<dynamic?> HoanVeAsync(HoanVeRequest request)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            return await conn.QueryFirstOrDefaultAsync("sp_RefundTicket",
                new { request.TicketId, request.UserId, request.Reason },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<bool> DoiGheAsync(DoiGheRequest request)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            const string sql = @"
                UPDATE Ve SET SeatId = @NewSeatId, Price = dbo.fn_TicketPrice(ShowtimeId, @NewSeatId)
                WHERE Id = @TicketId AND IsDeleted = 0 AND [Status] IN ('Holding','Paid')
                  AND NOT EXISTS (
                      SELECT 1
                      FROM Ve v2 WITH (UPDLOCK, HOLDLOCK)
                      WHERE v2.ShowtimeId = Ve.ShowtimeId
                        AND v2.SeatId = @NewSeatId
                        AND v2.IsDeleted = 0
                        AND v2.[Status] IN ('Holding','Paid','CheckedIn')
                  )";
            return await conn.ExecuteAsync(sql, request) > 0;
        }
    }
}