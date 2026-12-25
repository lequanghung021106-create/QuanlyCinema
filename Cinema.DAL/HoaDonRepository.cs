using System;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Cinema.DTOs;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Cinema.DAL
{
    public interface IHoaDonRepository
    {
        Task<bool> ThanhToanVeAsync(ThanhToanRequest request);
        Task<bool> KiemVeQrCodeAsync(KiemVeRequest request);
        Task<dynamic?> LayThongTinVeInAsync(Guid ticketId);
        Task<ThongTinInVeHoaDonDto?> LayThongTinInPdfAsync(Guid id);
    }

    public class HoaDonRepository : IHoaDonRepository
    {
        private readonly string _chuoiKetNoi;
        public HoaDonRepository(IConfiguration config) => _chuoiKetNoi = config.GetConnectionString("DefaultConnection")!;

        public async Task<bool> ThanhToanVeAsync(ThanhToanRequest request)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            var p = new DynamicParameters();
            p.Add("@ReservationId", request.ReservationId);
            p.Add("@PaymentMethod", request.PaymentMethod);
            p.Add("@TransactionId", request.TransactionId);

            var rows = await conn.ExecuteAsync("sp_ConfirmPaymentAndGenerateQR", p, commandType: CommandType.StoredProcedure);
            return rows != 0;
        }

        public async Task<bool> KiemVeQrCodeAsync(KiemVeRequest request)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            string sql = @"
                UPDATE Ve 
                SET Status = 'CheckedIn', CheckedInAt = SYSUTCDATETIME()
                WHERE QrCode = @QrCode AND Status = 'Paid' AND IsDeleted = 0";
            return await conn.ExecuteAsync(sql, request) > 0;
        }

        public async Task<dynamic?> LayThongTinVeInAsync(Guid ticketId)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            string sql = "SELECT Id, QrCode, Status, Price FROM Ve WHERE Id = @TicketId AND IsDeleted = 0";
            return await conn.QueryFirstOrDefaultAsync(sql, new { TicketId = ticketId });
        }

        public async Task<ThongTinInVeHoaDonDto?> LayThongTinInPdfAsync(Guid id)
        {
            using var conn = new SqlConnection(_chuoiKetNoi);
            const string sql = @"
                DECLARE @ReservationId UNIQUEIDENTIFIER;

                -- 1. Tra cứu theo HoaDon.Id
                SELECT TOP (1) @ReservationId = tt.ReservationId
                FROM HoaDon hd
                INNER JOIN ThanhToan tt ON tt.Id = hd.PaymentId
                INNER JOIN DonDatVe d   ON d.Id = tt.ReservationId AND d.IsDeleted = 0
                WHERE hd.Id = @Id;

                -- 2. Tra cứu theo DonDatVe.Id (ReservationId)
                IF @ReservationId IS NULL
                BEGIN
                    SELECT TOP (1) @ReservationId = d.Id
                    FROM DonDatVe d
                    WHERE d.Id = @Id AND d.IsDeleted = 0;
                END

                -- 3. Tra cứu theo Ve.Id (TicketId)
                IF @ReservationId IS NULL
                BEGIN
                    SELECT TOP (1) @ReservationId = v.ReservationId
                    FROM Ve v
                    INNER JOIN DonDatVe d ON d.Id = v.ReservationId AND d.IsDeleted = 0
                    WHERE v.Id = @Id AND v.IsDeleted = 0;
                END

                SELECT TOP (1)
                       d.Id                                       AS ReservationId,
                       d.Code                                     AS ReservationCode,
                       hd.Id                                      AS InvoiceId,
                       hd.InvoiceNo                               AS InvoiceNo,
                       hd.InvoiceDate                             AS InvoiceDate,
                       u.FullName                                 AS CustomerName,
                       u.Email                                    AS CustomerEmail,
                       u.Phone                                    AS CustomerPhone,
                       p.Title                                    AS MovieTitle,
                       pc.Name                                    AS AuditoriumName,
                       s.StartTime                                AS StartTime,
                       s.EndTime                                  AS EndTime,
                       ISNULL(hd.SubTotal, d.TotalAmount)         AS SubTotal,
                       ISNULL(hd.TaxAmount, 0)                    AS TaxAmount,
                       ISNULL(hd.TotalAmount, d.TotalAmount)      AS TotalAmount,
                       ISNULL(tt.PaymentMethod, 'N/A')            AS PaymentMethod,
                       ISNULL(tt.[Status], d.[Status])            AS PaymentStatus,
                       d.[Status]                                 AS ReservationStatus
                FROM DonDatVe d
                INNER JOIN NguoiDung u   ON u.Id = d.UserId
                INNER JOIN Ve v0         ON v0.ReservationId = d.Id AND v0.IsDeleted = 0
                INNER JOIN SuatChieu s   ON s.Id = v0.ShowtimeId
                INNER JOIN Phim p        ON p.Id = s.MovieId
                INNER JOIN PhongChieu pc ON pc.Id = s.AuditoriumId
                LEFT JOIN ThanhToan tt   ON tt.ReservationId = d.Id AND tt.[Status] = 'Success'
                LEFT JOIN HoaDon hd      ON hd.PaymentId = tt.Id
                WHERE d.Id = @ReservationId AND d.IsDeleted = 0
                ORDER BY CASE WHEN v0.Id = @Id THEN 0 ELSE 1 END, v0.CreatedAt ASC;

                SELECT v.Id                            AS TicketId,
                       CONCAT(g.SeatRow, g.SeatNumber) AS SeatCode,
                       g.SeatTypeCode                  AS SeatType,
                       v.Price                         AS Price,
                       v.[Status]                      AS TicketStatus,
                       v.QrCode                        AS QrCode
                FROM Ve v
                INNER JOIN Ghe g ON g.Id = v.SeatId
                WHERE v.ReservationId = @ReservationId
                  AND v.IsDeleted = 0
                ORDER BY CASE WHEN v.Id = @Id THEN 0 ELSE 1 END, g.SeatRow, g.SeatNumber;";

            using var multi = await conn.QueryMultipleAsync(sql, new { Id = id });
            var info = await multi.ReadFirstOrDefaultAsync<ThongTinInVeHoaDonDto>();
            if (info == null)
                return null;

            info.Tickets = (await multi.ReadAsync<ChiTietVeInDto>()).ToList();
            return info;
        }
    }
}