USE master;
GO
IF DB_ID('QuanLyCinema') IS NOT NULL
BEGIN
    ALTER DATABASE QuanLyCinema SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE QuanLyCinema;
END
GO
CREATE DATABASE QuanLyCinema;
GO
USE QuanLyCinema;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- ==========================================================================
-- 1. BẢNG PHỤ TRỢ, PHÂN QUYỀN & NGƯỜI DÙNG
-- ==========================================================================
CREATE TABLE BangSo (N INT NOT NULL PRIMARY KEY);
INSERT INTO BangSo (N)
SELECT TOP (10000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL))
FROM sys.all_objects a CROSS JOIN sys.all_objects b;

CREATE SEQUENCE dbo.seq_InvoiceNo AS INT START WITH 1 INCREMENT BY 1;

CREATE TABLE VaiTro (
    Id            INT IDENTITY(1,1) PRIMARY KEY,
    Code          VARCHAR(20)   NOT NULL UNIQUE,
    Name          NVARCHAR(100) NOT NULL,
    [Description] NVARCHAR(255) NULL,
    IsDeleted     BIT           NOT NULL DEFAULT 0
);

CREATE TABLE NguoiDung (
    Id               INT IDENTITY(1,1) PRIMARY KEY,
    FullName         NVARCHAR(100) NOT NULL,
    Email            VARCHAR(100)  NOT NULL CHECK (Email LIKE '%_@_%._%'),
    Phone            VARCHAR(20)   NULL,
    PasswordHash     VARCHAR(255)  NOT NULL,
    PasswordSalt     VARCHAR(255)  NULL,
    RoleId           INT           NOT NULL DEFAULT 4 REFERENCES VaiTro(Id),
    TwoFactorEnabled BIT           NOT NULL DEFAULT 0,
    TwoFactorSecret  VARCHAR(255)  NULL,
    IsActive         BIT           NOT NULL DEFAULT 1,
    IsDeleted        BIT           NOT NULL DEFAULT 0,
    CreatedAt        DATETIME2(3)  NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt        DATETIME2(3)  NULL,
    RowVer           ROWVERSION
);
CREATE UNIQUE INDEX UX_Users_Email ON NguoiDung(Email) WHERE IsDeleted = 0;

CREATE TABLE NguoiDungVaiTro (
    UserId INT NOT NULL REFERENCES NguoiDung(Id),
    RoleId INT NOT NULL REFERENCES VaiTro(Id),
    PRIMARY KEY (UserId, RoleId)
);

CREATE TABLE TokenLamMoi (
    Id        BIGINT IDENTITY(1,1) PRIMARY KEY,
    UserId    INT NOT NULL REFERENCES NguoiDung(Id),
    Token     VARCHAR(255) NOT NULL UNIQUE,
    ExpiresAt DATETIME2(0) NOT NULL,
    RevokedAt DATETIME2(0) NULL,
    CreatedAt DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE TokenDatLaiMatKhau (
    Id        BIGINT IDENTITY(1,1) PRIMARY KEY,
    UserId    INT NOT NULL REFERENCES NguoiDung(Id),
    Token     VARCHAR(255) NOT NULL UNIQUE,
    ExpiresAt DATETIME2(0) NOT NULL,
    UsedAt    DATETIME2(0) NULL
);

-- ==========================================================================
-- 2. PHIM, PHÒNG CHIẾU, GHẾ, QUY TẮC GIÁ & SUẤT CHIẾU
-- ==========================================================================
CREATE TABLE Phim (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    Title       NVARCHAR(255) NOT NULL,
    Genre       NVARCHAR(100) NULL,
    Duration    INT           NOT NULL CHECK (Duration BETWEEN 1 AND 600),
    Rating      VARCHAR(10)   NULL CHECK (Rating IN ('P','K','T13','T16','T18','C13','C16','C18')),
    [Language]  NVARCHAR(50)  NULL,
    ReleaseDate DATE          NULL,
    PosterUrl   VARCHAR(255)  NULL,
    [Status]    VARCHAR(20)   NOT NULL DEFAULT 'Showing' CHECK ([Status] IN ('ComingSoon','Showing','Ended')),
    IsDeleted   BIT           NOT NULL DEFAULT 0,
    CreatedAt   DATETIME2(3)  NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt   DATETIME2(3)  NULL,
    RowVer      ROWVERSION
);
CREATE INDEX IX_Movies_Title ON Phim(Title) INCLUDE (Genre, Duration, Rating);

CREATE TABLE PhongChieu (
    Id         INT IDENTITY(1,1) PRIMARY KEY,
    Name       NVARCHAR(100) NOT NULL UNIQUE,
    TotalSeats INT NOT NULL CHECK (TotalSeats > 0),
    [Status]   NVARCHAR(50) NOT NULL DEFAULT N'Active',
    IsDeleted  BIT NOT NULL DEFAULT 0,
    CreatedAt  DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt  DATETIME2(3) NULL
);

CREATE TABLE LoaiGhe (
    Code            VARCHAR(20)  PRIMARY KEY,
    Name            NVARCHAR(50) NOT NULL,
    PriceMultiplier DECIMAL(5,2) NOT NULL CHECK (PriceMultiplier > 0)
);

CREATE TABLE Ghe (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    AuditoriumId INT         NOT NULL REFERENCES PhongChieu(Id),
    SeatRow      VARCHAR(5)  NOT NULL,
    SeatNumber   INT         NOT NULL CHECK (SeatNumber > 0),
    SeatTypeCode VARCHAR(20) NOT NULL DEFAULT 'Normal' REFERENCES LoaiGhe(Code),
    IsActive     BIT         NOT NULL DEFAULT 1,
    UNIQUE (AuditoriumId, SeatRow, SeatNumber)
);

CREATE TABLE QuyTacGia (
    Id         INT IDENTITY(1,1) PRIMARY KEY,
    Name       NVARCHAR(100) NOT NULL,
    DayType    VARCHAR(10)   NOT NULL CHECK (DayType IN ('Weekday','Weekend','All')),
    FromHour   INT NOT NULL CHECK (FromHour BETWEEN 0 AND 23),
    ToHour     INT NOT NULL CHECK (ToHour   BETWEEN 1 AND 24),
    Multiplier DECIMAL(5,2) NOT NULL CHECK (Multiplier > 0),
    Priority   INT NOT NULL DEFAULT 0,
    IsActive   BIT NOT NULL DEFAULT 1,
    CHECK (ToHour > FromHour)
);

CREATE TABLE SuatChieu (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    MovieId      INT NOT NULL REFERENCES Phim(Id),
    AuditoriumId INT NOT NULL REFERENCES PhongChieu(Id),
    StartTime    DATETIME2(0) NOT NULL,
    EndTime      DATETIME2(0) NOT NULL,
    BasePrice    DECIMAL(18,2) NOT NULL CHECK (BasePrice >= 0),
    [Status]     VARCHAR(20) NOT NULL DEFAULT 'Open' CHECK ([Status] IN ('Open', 'Scheduled', 'Closed', 'Cancelled')),
    IsDeleted    BIT NOT NULL DEFAULT 0,
    CreatedAt    DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt    DATETIME2(3) NULL,
    RowVer       ROWVERSION,
    CHECK (EndTime > StartTime)
);
CREATE INDEX IX_Showtimes_Movie_Start ON SuatChieu(MovieId, StartTime);
CREATE INDEX IX_Showtimes_Aud_Start   ON SuatChieu(AuditoriumId, StartTime) INCLUDE (EndTime);

-- ==========================================================================
-- 3. ĐẶT VÉ, THANH TOÁN, HÓA ĐƠN, HOÀN VÉ & HỆ THỐNG
-- ==========================================================================
CREATE TABLE DonDatVe (
    Id              UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID() PRIMARY KEY NONCLUSTERED,
    Code            VARCHAR(20)   NOT NULL UNIQUE,
    UserId          INT           NOT NULL REFERENCES NguoiDung(Id),
    ReservationTime DATETIME2(3)  NOT NULL DEFAULT SYSUTCDATETIME(),
    ExpiresAt       DATETIME2(0)  NULL,
    TotalAmount     DECIMAL(18,2) NOT NULL CHECK (TotalAmount >= 0),
    [Status]        VARCHAR(20)   NOT NULL DEFAULT 'Pending' CHECK ([Status] IN ('Pending','Confirmed','Cancelled','Expired','Refunded')),
    IsDeleted       BIT           NOT NULL DEFAULT 0,
    RowVer          ROWVERSION
);
CREATE INDEX IX_Res_User   ON DonDatVe(UserId, ReservationTime DESC);
CREATE INDEX IX_Res_Status ON DonDatVe([Status], ExpiresAt);

CREATE TABLE Ve (
    Id            UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID() PRIMARY KEY NONCLUSTERED,
    ReservationId UNIQUEIDENTIFIER NOT NULL REFERENCES DonDatVe(Id),
    ShowtimeId    INT NOT NULL REFERENCES SuatChieu(Id),
    SeatId        INT NOT NULL REFERENCES Ghe(Id),
    Price         DECIMAL(18,2) NOT NULL CHECK (Price >= 0),
    QrCode        VARCHAR(64)   NULL,
    HoldExpiresAt DATETIME2(0)  NULL,
    CheckedInAt   DATETIME2(0)  NULL,
    [Status]      VARCHAR(20)   NOT NULL DEFAULT 'Holding' CHECK ([Status] IN ('Holding','Paid','CheckedIn','Cancelled','Expired','Refunded')),
    IsDeleted     BIT           NOT NULL DEFAULT 0,
    CreatedAt     DATETIME2(3)  NOT NULL DEFAULT SYSUTCDATETIME(),
    RowVer        ROWVERSION
);
CREATE UNIQUE INDEX UX_Tickets_Showtime_Seat ON Ve(ShowtimeId, SeatId) WHERE [Status] IN ('Holding','Paid','CheckedIn') AND IsDeleted = 0;
CREATE UNIQUE INDEX UX_Tickets_Qr            ON Ve(QrCode) WHERE QrCode IS NOT NULL;
CREATE INDEX IX_Tickets_Res                  ON Ve(ReservationId);
CREATE INDEX IX_Tickets_Showtime_Status      ON Ve(ShowtimeId, [Status]) INCLUDE (Price);

CREATE TABLE ThanhToan (
    Id            UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID() PRIMARY KEY NONCLUSTERED,
    ReservationId UNIQUEIDENTIFIER NOT NULL REFERENCES DonDatVe(Id),
    PaymentMethod VARCHAR(50)   NOT NULL CHECK (PaymentMethod IN ('VNPay','Momo','ZaloPay','Cash','Card')),
    PaymentDate   DATETIME2(3)  NOT NULL DEFAULT SYSUTCDATETIME(),
    Amount        DECIMAL(18,2) NOT NULL CHECK (Amount >= 0),
    TransactionId VARCHAR(100)  NULL,
    [Status]      VARCHAR(20)   NOT NULL DEFAULT 'Success' CHECK ([Status] IN ('Pending','Success','Failed','Refunded'))
);
CREATE UNIQUE INDEX UX_Pay_Txn         ON ThanhToan(TransactionId) WHERE TransactionId IS NOT NULL;
CREATE UNIQUE INDEX UX_Pay_Res_Success ON ThanhToan(ReservationId) WHERE [Status] = 'Success';

CREATE TABLE HoaDon (
    Id          UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID() PRIMARY KEY NONCLUSTERED,
    InvoiceNo   VARCHAR(20) NOT NULL UNIQUE
                DEFAULT ('INV' + RIGHT('0000000' + CAST(NEXT VALUE FOR dbo.seq_InvoiceNo AS VARCHAR(10)), 7)),
    PaymentId   UNIQUEIDENTIFIER NOT NULL UNIQUE REFERENCES ThanhToan(Id),
    InvoiceDate DATETIME2(3)  NOT NULL DEFAULT SYSUTCDATETIME(),
    SubTotal    DECIMAL(18,2) NOT NULL CHECK (SubTotal >= 0),
    TaxAmount   DECIMAL(18,2) NOT NULL DEFAULT 0,
    TotalAmount DECIMAL(18,2) NOT NULL CHECK (TotalAmount >= 0),
    PdfUrl      VARCHAR(255)  NULL
);

CREATE TABLE HoanVe (
    Id         BIGINT IDENTITY(1,1) PRIMARY KEY,
    TicketId   UNIQUEIDENTIFIER NOT NULL REFERENCES Ve(Id),
    RefundRate DECIMAL(5,2)  NOT NULL,
    Amount     DECIMAL(18,2) NOT NULL,
    Reason     NVARCHAR(255) NULL,
    CreatedBy  INT NULL REFERENCES NguoiDung(Id),
    CreatedAt  DATETIME2(3)  NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE NhatKyKiemToan (
    Id        BIGINT IDENTITY(1,1) PRIMARY KEY,
    TableName SYSNAME       NOT NULL,
    RecordId  NVARCHAR(64)  NOT NULL,
    [Action]  VARCHAR(20)   NOT NULL CHECK ([Action] IN ('INSERT','UPDATE','DELETE')),
    ChangedBy INT           NULL,
    ChangedAt DATETIME2(3)  NOT NULL DEFAULT SYSUTCDATETIME(),
    OldData   NVARCHAR(MAX) NULL,
    NewData   NVARCHAR(MAX) NULL
);
CREATE INDEX IX_Audit_Table ON NhatKyKiemToan(TableName, RecordId, ChangedAt DESC);

CREATE TABLE ThongBao (
    Id        BIGINT IDENTITY(1,1) PRIMARY KEY,
    UserId    INT NOT NULL REFERENCES NguoiDung(Id),
    Channel   VARCHAR(20)   NOT NULL CHECK (Channel IN ('Email','InApp','SMS')),
    Title     NVARCHAR(200) NOT NULL,
    Content   NVARCHAR(MAX) NULL,
    IsRead    BIT NOT NULL DEFAULT 0,
    CreatedAt DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE HangDoiCongViec (
    Id          BIGINT IDENTITY(1,1) PRIMARY KEY,
    JobType     VARCHAR(50)   NOT NULL,
    Payload     NVARCHAR(MAX) NULL,
    [Status]    VARCHAR(20)   NOT NULL DEFAULT 'Queued' CHECK ([Status] IN ('Queued','Running','Done','Failed')),
    RetryCount  INT           NOT NULL DEFAULT 0,
    LastError   NVARCHAR(MAX) NULL,
    CreatedAt   DATETIME2(3)  NOT NULL DEFAULT SYSUTCDATETIME(),
    ProcessedAt DATETIME2(3)  NULL
);
CREATE INDEX IX_Job_Status ON HangDoiCongViec([Status], CreatedAt);

CREATE TABLE GioiHanTruyCapApi (
    Id          BIGINT IDENTITY(1,1) PRIMARY KEY,
    ClientKey   VARCHAR(100) NOT NULL,
    Endpoint    VARCHAR(100) NOT NULL,
    WindowStart DATETIME2(0) NOT NULL,
    HitCount    INT NOT NULL DEFAULT 1,
    UNIQUE (ClientKey, Endpoint, WindowStart)
);

CREATE TYPE dbo.SeatIdList AS TABLE (SeatId INT NOT NULL PRIMARY KEY);
GO

-- ==========================================================================
-- 4. TRIGGERS & FUNCTIONS TÍNH GIÁ
-- ==========================================================================
CREATE OR ALTER TRIGGER trg_Showtimes_NoOverlap
ON SuatChieu AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1 FROM inserted i
        JOIN SuatChieu s ON s.AuditoriumId = i.AuditoriumId AND s.Id <> i.Id
                        AND s.IsDeleted = 0 AND s.[Status] <> 'Cancelled'
        WHERE i.IsDeleted = 0 AND i.[Status] <> 'Cancelled' AND i.StartTime < s.EndTime AND s.StartTime < i.EndTime
    )
    BEGIN
        RAISERROR (N'Suất chiếu bị trùng giờ trong cùng một phòng chiếu.', 16, 1);
        ROLLBACK TRANSACTION;
    END
END
GO

CREATE OR ALTER TRIGGER trg_Movies_Audit
ON Phim AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO NhatKyKiemToan (TableName, RecordId, [Action], NewData)
    SELECT 'Phim', CAST(i.Id AS NVARCHAR(64)),
           CASE WHEN EXISTS (SELECT 1 FROM deleted d WHERE d.Id = i.Id) THEN 'UPDATE' ELSE 'INSERT' END,
           (SELECT m.* FROM Phim m WHERE m.Id = i.Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)
    FROM inserted i;

    INSERT INTO NhatKyKiemToan (TableName, RecordId, [Action], OldData)
    SELECT 'Phim', CAST(d.Id AS NVARCHAR(64)), 'DELETE', NULL
    FROM deleted d WHERE NOT EXISTS (SELECT 1 FROM inserted i WHERE i.Id = d.Id);
END
GO

CREATE OR ALTER FUNCTION dbo.fn_TimeMultiplier (@StartTime DATETIME2(0))
RETURNS DECIMAL(5,2)
AS
BEGIN
    DECLARE @dayType VARCHAR(10) = CASE WHEN ((DATEDIFF(DAY, '19000101', @StartTime) % 7) + 1) >= 6 THEN 'Weekend' ELSE 'Weekday' END;
    DECLARE @h INT = DATEPART(HOUR, @StartTime), @m DECIMAL(5,2);
    SELECT TOP (1) @m = Multiplier FROM QuyTacGia
    WHERE IsActive = 1 AND (DayType = @dayType OR DayType = 'All') AND @h >= FromHour AND @h < ToHour
    ORDER BY Priority DESC, Id;
    RETURN ISNULL(@m, 1.00);
END
GO

CREATE OR ALTER FUNCTION dbo.fn_TicketPrice (@ShowtimeId INT, @SeatId INT)
RETURNS DECIMAL(18,2)
AS
BEGIN
    DECLARE @price DECIMAL(18,2);
    SELECT @price = ROUND(st.BasePrice * sty.PriceMultiplier * dbo.fn_TimeMultiplier(st.StartTime) / 1000.0, 0) * 1000
    FROM SuatChieu st
    JOIN Ghe se      ON se.Id = @SeatId
    JOIN LoaiGhe sty ON sty.Code = se.SeatTypeCode
    WHERE st.Id = @ShowtimeId;
    RETURN ISNULL(@price, 0);
END
GO

-- ==========================================================================
-- 5. STORED PROCEDURES NGHIỆP VỤ (ĐÃ ĐỒNG BỘ THAM SỐ VỚI API)
-- ==========================================================================
CREATE OR ALTER PROCEDURE sp_ReleaseExpiredHolds
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Ve SET [Status] = 'Expired'
    WHERE [Status] = 'Holding' AND HoldExpiresAt < SYSUTCDATETIME() AND IsDeleted = 0;

    UPDATE DonDatVe SET [Status] = 'Expired'
    WHERE [Status] = 'Pending' AND ExpiresAt < SYSUTCDATETIME() AND IsDeleted = 0;
END
GO

CREATE OR ALTER PROCEDURE sp_HoldSeats
    @UserId        INT,
    @ShowtimeId    INT,
    @SeatIds       dbo.SeatIdList READONLY,
    @HoldMinutes   INT = 10,
    @ReservationId UNIQUEIDENTIFIER = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    EXEC sp_ReleaseExpiredHolds;

    DECLARE @AudId INT, @Start DATETIME2(0), @Status VARCHAR(20);
    SELECT @AudId = AuditoriumId, @Start = StartTime, @Status = [Status]
    FROM SuatChieu WHERE Id = @ShowtimeId AND IsDeleted = 0;

    IF @AudId IS NULL                       THROW 50010, N'Suất chiếu không tồn tại.', 1;
    IF @Status NOT IN ('Open', 'Scheduled') THROW 50011, N'Suất chiếu đã đóng hoặc bị huỷ.', 1;
    IF @Start <= SYSUTCDATETIME()           THROW 50012, N'Suất chiếu đã bắt đầu, không thể đặt vé.', 1;
    IF NOT EXISTS (SELECT 1 FROM @SeatIds)  THROW 50013, N'Chưa chọn ghế.', 1;
    IF EXISTS (SELECT 1 FROM @SeatIds x LEFT JOIN Ghe s ON s.Id = x.SeatId AND s.AuditoriumId = @AudId AND s.IsActive = 1 WHERE s.Id IS NULL)
        THROW 50014, N'Ghế không hợp lệ với phòng chiếu của suất này.', 1;

    BEGIN TRY
        BEGIN TRAN;
        IF EXISTS (SELECT 1 FROM Ve t WITH (UPDLOCK, HOLDLOCK) JOIN @SeatIds x ON x.SeatId = t.SeatId
                   WHERE t.ShowtimeId = @ShowtimeId AND t.IsDeleted = 0 AND t.[Status] IN ('Holding','Paid','CheckedIn'))
            THROW 50001, N'Ghế đã có người đặt. Vui lòng chọn ghế khác!', 1;

        DECLARE @Total DECIMAL(18,2) = (SELECT SUM(dbo.fn_TicketPrice(@ShowtimeId, x.SeatId)) FROM @SeatIds x);
        SET @ReservationId = NEWID();
        DECLARE @Expire DATETIME2(0) = DATEADD(MINUTE, @HoldMinutes, SYSUTCDATETIME());

        INSERT INTO DonDatVe (Id, Code, UserId, ExpiresAt, TotalAmount, [Status])
        VALUES (@ReservationId, 'RES' + RIGHT(REPLACE(CONVERT(VARCHAR(36), @ReservationId), '-', ''), 10), @UserId, @Expire, @Total, 'Pending');

        INSERT INTO Ve (ReservationId, ShowtimeId, SeatId, Price, HoldExpiresAt, [Status])
        SELECT @ReservationId, @ShowtimeId, x.SeatId, dbo.fn_TicketPrice(@ShowtimeId, x.SeatId), @Expire, 'Holding'
        FROM @SeatIds x;

        COMMIT TRAN;
        SELECT @ReservationId AS ReservationId, @Total AS TotalAmount, @Expire AS ExpiresAt;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE sp_ConfirmPayment
    @ReservationId UNIQUEIDENTIFIER,
    @PaymentMethod VARCHAR(50)  = 'VNPay',
    @TransactionId VARCHAR(100) = NULL,
    @TaxRate       DECIMAL(5,2) = 0.08
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @PaymentMethod = ISNULL(NULLIF(LTRIM(RTRIM(@PaymentMethod)), ''), 'VNPay');
    IF NULLIF(LTRIM(RTRIM(@TransactionId)), '') IS NULL
        SET @TransactionId = 'TXN_' + REPLACE(CONVERT(VARCHAR(36), NEWID()), '-', '');

    BEGIN TRY
        BEGIN TRAN;
        DECLARE @Status VARCHAR(20), @Amount DECIMAL(18,2), @Expire DATETIME2(0);
        SELECT @Status = [Status], @Amount = TotalAmount, @Expire = ExpiresAt
        FROM DonDatVe WITH (UPDLOCK, ROWLOCK) WHERE Id = @ReservationId AND IsDeleted = 0;

        IF @Status IS NULL            THROW 50020, N'Đơn đặt vé không tồn tại.', 1;
        IF @Status = 'Confirmed'      THROW 50021, N'Đơn này đã thanh toán rồi.', 1;
        IF @Status <> 'Pending'       THROW 50022, N'Đơn không ở trạng thái chờ thanh toán.', 1;
        IF @Expire < SYSUTCDATETIME() THROW 50023, N'Đơn đã hết hạn giữ ghế.', 1;

        DECLARE @PaymentId UNIQUEIDENTIFIER = NEWID();
        INSERT INTO ThanhToan (Id, ReservationId, PaymentMethod, Amount, TransactionId, [Status])
        VALUES (@PaymentId, @ReservationId, @PaymentMethod, @Amount, @TransactionId, 'Success');

        UPDATE Ve SET [Status] = 'Paid', HoldExpiresAt = NULL,
                      QrCode = CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', CONVERT(VARCHAR(36), Id)), 2)
        WHERE ReservationId = @ReservationId AND [Status] = 'Holding' AND IsDeleted = 0;

        UPDATE DonDatVe SET [Status] = 'Confirmed', ExpiresAt = NULL WHERE Id = @ReservationId;

        DECLARE @Tax DECIMAL(18,2) = ROUND(@Amount * @TaxRate, 0);
        INSERT INTO HoaDon (PaymentId, SubTotal, TaxAmount, TotalAmount)
        VALUES (@PaymentId, @Amount, @Tax, @Amount + @Tax);

        INSERT INTO HangDoiCongViec (JobType, Payload)
        VALUES ('ExportInvoicePdf', CONCAT('{"reservationId":"', CONVERT(VARCHAR(36), @ReservationId), '"}')),
               ('SendMail',         CONCAT('{"reservationId":"', CONVERT(VARCHAR(36), @ReservationId), '","template":"booking_success"}'));

        COMMIT TRAN;
        SELECT i.Id AS InvoiceId, i.InvoiceNo, i.TotalAmount, p.Id AS PaymentId
        FROM HoaDon i JOIN ThanhToan p ON p.Id = i.PaymentId WHERE p.Id = @PaymentId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE sp_ConfirmPaymentAndGenerateQR
    @ReservationId UNIQUEIDENTIFIER,
    @PaymentMethod VARCHAR(50)  = 'VNPay',
    @TransactionId VARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @PaymentMethod = ISNULL(NULLIF(LTRIM(RTRIM(@PaymentMethod)), ''), 'VNPay');

    EXEC sp_ConfirmPayment
        @ReservationId = @ReservationId,
        @PaymentMethod = @PaymentMethod,
        @TransactionId = @TransactionId;
END
GO

CREATE OR ALTER PROCEDURE sp_CheckInTicket
    @QrCode VARCHAR(64)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @TicketId UNIQUEIDENTIFIER, @Status VARCHAR(20), @Start DATETIME2(0);
    SELECT @TicketId = t.Id, @Status = t.[Status], @Start = s.StartTime
    FROM Ve t JOIN SuatChieu s ON s.Id = t.ShowtimeId
    WHERE t.QrCode = @QrCode AND t.IsDeleted = 0;

    IF @TicketId IS NULL BEGIN SELECT 0 AS Success, N'Vé không tồn tại!' AS [Message]; RETURN; END
    IF @Status = 'CheckedIn' BEGIN SELECT 0 AS Success, N'Vé này đã được check-in trước đó!' AS [Message]; RETURN; END
    IF @Status <> 'Paid' BEGIN SELECT 0 AS Success, N'Vé chưa thanh toán hoặc đã bị huỷ!' AS [Message]; RETURN; END
    IF @Start < DATEADD(MINUTE, -30, SYSUTCDATETIME()) BEGIN SELECT 0 AS Success, N'Suất chiếu đã bắt đầu quá lâu, vé không còn hiệu lực!' AS [Message]; RETURN; END

    UPDATE Ve SET [Status] = 'CheckedIn', CheckedInAt = SYSUTCDATETIME() WHERE Id = @TicketId;
    SELECT 1 AS Success, N'Check-in thành công!' AS [Message], @TicketId AS TicketId;
END
GO

CREATE OR ALTER PROCEDURE sp_RefundTicket
    @TicketId UNIQUEIDENTIFIER,
    @UserId   INT = NULL,
    @Reason   NVARCHAR(255) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @UserId IS NOT NULL AND (@UserId <= 0 OR NOT EXISTS (SELECT 1 FROM NguoiDung WHERE Id = @UserId AND IsDeleted = 0))
        SET @UserId = NULL;

    BEGIN TRY
        BEGIN TRAN;
        DECLARE @Status VARCHAR(20), @Price DECIMAL(18,2), @Start DATETIME2(0), @ReservationId UNIQUEIDENTIFIER;
        SELECT @Status = t.[Status], @Price = t.Price, @Start = s.StartTime, @ReservationId = t.ReservationId
        FROM Ve t WITH (UPDLOCK) JOIN SuatChieu s ON s.Id = t.ShowtimeId
        WHERE t.Id = @TicketId AND t.IsDeleted = 0;

        IF @Status IS NULL   THROW 50030, N'Vé không tồn tại.', 1;
        IF @Status <> 'Paid' THROW 50031, N'Chỉ hoàn được vé đã thanh toán và chưa check-in.', 1;

        DECLARE @Hours INT = DATEDIFF(HOUR, SYSUTCDATETIME(), @Start);
        DECLARE @Rate DECIMAL(5,2) = CASE WHEN @Hours >= 24 THEN 1.00 WHEN @Hours >= 2 THEN 0.70 ELSE 0.00 END;
        IF @Rate = 0 THROW 50032, N'Đã quá hạn huỷ vé (dưới 2 giờ trước suất chiếu).', 1;

        UPDATE Ve SET [Status] = 'Refunded' WHERE Id = @TicketId;
        INSERT INTO HoanVe (TicketId, RefundRate, Amount, Reason, CreatedBy)
        VALUES (@TicketId, @Rate, ROUND(@Price * @Rate, 0), @Reason, @UserId);

        IF NOT EXISTS (SELECT 1 FROM Ve WHERE ReservationId = @ReservationId AND IsDeleted = 0 AND [Status] <> 'Refunded')
            UPDATE DonDatVe SET [Status] = 'Refunded' WHERE Id = @ReservationId;

        COMMIT TRAN;
        SELECT 1 AS Success, ROUND(@Price * @Rate, 0) AS RefundAmount, @Rate AS RefundRate;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE sp_ChangeSeat
    @TicketId  UNIQUEIDENTIFIER,
    @NewSeatId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRAN;
        DECLARE @ShowtimeId INT, @Status VARCHAR(20), @AudId INT;
        SELECT @ShowtimeId = t.ShowtimeId, @Status = t.[Status], @AudId = s.AuditoriumId
        FROM Ve t WITH (UPDLOCK) JOIN SuatChieu s ON s.Id = t.ShowtimeId
        WHERE t.Id = @TicketId AND t.IsDeleted = 0;

        IF @Status NOT IN ('Holding','Paid') THROW 50040, N'Vé không thể đổi ghế.', 1;
        IF NOT EXISTS (SELECT 1 FROM Ghe WHERE Id = @NewSeatId AND AuditoriumId = @AudId AND IsActive = 1)
            THROW 50041, N'Ghế mới không thuộc phòng chiếu này.', 1;
        IF EXISTS (SELECT 1 FROM Ve WITH (UPDLOCK, HOLDLOCK) WHERE ShowtimeId = @ShowtimeId AND SeatId = @NewSeatId AND IsDeleted = 0 AND [Status] IN ('Holding','Paid','CheckedIn'))
            THROW 50042, N'Ghế mới đã có người đặt.', 1;

        UPDATE Ve SET SeatId = @NewSeatId, Price = dbo.fn_TicketPrice(@ShowtimeId, @NewSeatId) WHERE Id = @TicketId;
        COMMIT TRAN;
        SELECT 1 AS Success;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE sp_SearchMovies
    @Keyword  NVARCHAR(200) = NULL,
    @Genre    NVARCHAR(100) = NULL,
    @Rating   VARCHAR(10)   = NULL,
    @SortBy   VARCHAR(20)   = 'Title',
    @SortDir  VARCHAR(4)    = 'ASC',
    @Page     INT           = 1,
    @PageSize INT           = 10
AS
BEGIN
    SET NOCOUNT ON;
    IF @Page < 1 SET @Page = 1;
    IF @PageSize NOT BETWEEN 1 AND 100 SET @PageSize = 10;
    SET @SortBy  = ISNULL(NULLIF(LTRIM(RTRIM(@SortBy)),  ''), 'Title');
    SET @SortDir = ISNULL(NULLIF(LTRIM(RTRIM(@SortDir)), ''), 'ASC');

    ;WITH F AS (
        SELECT Id,
               Title,
               Genre,
               Duration,
               Rating,
               [Language],
               ReleaseDate,
               PosterUrl,
               [Status],
               COUNT(*) OVER () AS TotalRows
        FROM Phim
        WHERE IsDeleted = 0
          AND (@Keyword IS NULL OR @Keyword = N'' OR Title LIKE N'%' + @Keyword + N'%')
          AND (@Genre   IS NULL OR @Genre   = N'' OR Genre  = @Genre)
          AND (@Rating  IS NULL OR @Rating  = ''  OR Rating = @Rating)
    )
    SELECT Id, Title, Genre, Duration, Rating, [Language], ReleaseDate, PosterUrl, [Status], TotalRows
    FROM F
    ORDER BY
        CASE WHEN @SortBy = 'Title'       AND @SortDir = 'ASC'  THEN Title END ASC,
        CASE WHEN @SortBy = 'Title'       AND @SortDir = 'DESC' THEN Title END DESC,
        CASE WHEN @SortBy = 'Duration'    AND @SortDir = 'ASC'  THEN Duration END ASC,
        CASE WHEN @SortBy = 'Duration'    AND @SortDir = 'DESC' THEN Duration END DESC,
        CASE WHEN @SortBy = 'ReleaseDate' AND @SortDir = 'ASC'  THEN ReleaseDate END ASC,
        CASE WHEN @SortBy = 'ReleaseDate' AND @SortDir = 'DESC' THEN ReleaseDate END DESC,
        Id
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE sp_GetSeatMapWithDynamicPricing
    @ShowtimeId INT
AS
BEGIN
    SET NOCOUNT ON;
    EXEC sp_ReleaseExpiredHolds;

    SELECT s.Id                                                AS SeatId,
           CONCAT(s.SeatRow, s.SeatNumber)                     AS SeatCode,
           s.SeatTypeCode                                      AS SeatType,
           dbo.fn_TicketPrice(@ShowtimeId, s.Id)               AS FinalPrice,
           CASE
               WHEN t.Id IS NULL           THEN 'Available'
               WHEN t.[Status] = 'Holding' THEN 'Holding'
               ELSE 'Sold'
           END                                                 AS BookingStatus
    FROM SuatChieu st
    JOIN Ghe s     ON s.AuditoriumId = st.AuditoriumId AND s.IsActive = 1
    LEFT JOIN Ve t ON t.ShowtimeId = st.Id
                  AND t.SeatId = s.Id
                  AND t.IsDeleted = 0
                  AND t.[Status] IN ('Holding', 'Paid', 'CheckedIn')
    WHERE st.Id = @ShowtimeId
      AND st.IsDeleted = 0
    ORDER BY s.SeatRow, s.SeatNumber;
END
GO

CREATE OR ALTER PROCEDURE sp_GetSeatMap
    @ShowtimeId INT
AS
BEGIN
    SET NOCOUNT ON;
    EXEC sp_GetSeatMapWithDynamicPricing @ShowtimeId = @ShowtimeId;
END
GO

CREATE OR ALTER PROCEDURE sp_ApiRateLimit_Check
    @ClientKey VARCHAR(100), @Endpoint VARCHAR(100), @MaxRequests INT = 30, @WindowSec INT = 60
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Window DATETIME2(0) = DATEADD(SECOND, (DATEDIFF(SECOND, '20000101', SYSUTCDATETIME()) / @WindowSec) * @WindowSec, '20000101');
    MERGE GioiHanTruyCapApi AS tgt
    USING (SELECT @ClientKey AS K, @Endpoint AS E, @Window AS W) AS src
        ON tgt.ClientKey = src.K AND tgt.Endpoint = src.E AND tgt.WindowStart = src.W
    WHEN MATCHED THEN UPDATE SET HitCount = tgt.HitCount + 1
    WHEN NOT MATCHED THEN INSERT (ClientKey, Endpoint, WindowStart, HitCount) VALUES (src.K, src.E, src.W, 1);

    DECLARE @Hits INT = (SELECT HitCount FROM GioiHanTruyCapApi WHERE ClientKey = @ClientKey AND Endpoint = @Endpoint AND WindowStart = @Window);
    SELECT CASE WHEN @Hits > @MaxRequests THEN 0 ELSE 1 END AS Allowed, @Hits AS HitCount, @MaxRequests AS [Limit];
END
GO

-- ==========================================================================
-- 6. VIEWS & STORED PROCEDURE BÁO CÁO
-- ==========================================================================
CREATE OR ALTER VIEW vw_RevenueByMovie AS
SELECT m.Id AS MovieId, m.Title AS MovieTitle, m.Genre,
       COUNT(t.Id) AS TotalTicketsSold, ISNULL(SUM(t.Price), 0) AS TotalRevenue
FROM Phim m
LEFT JOIN SuatChieu s ON s.MovieId = m.Id AND s.IsDeleted = 0
LEFT JOIN Ve t        ON t.ShowtimeId = s.Id AND t.IsDeleted = 0 AND t.[Status] IN ('Paid','CheckedIn')
WHERE m.IsDeleted = 0
GROUP BY m.Id, m.Title, m.Genre;
GO

CREATE OR ALTER PROCEDURE sp_ReportRevenueByMovie
AS
BEGIN
    SET NOCOUNT ON;
    SELECT MovieId,
           MovieTitle AS Title,
           TotalTicketsSold,
           TotalRevenue
    FROM vw_RevenueByMovie
    ORDER BY TotalRevenue DESC, MovieId ASC;
END
GO

CREATE OR ALTER VIEW vw_RevenueByShowtime AS
SELECT s.Id AS ShowtimeId, m.Title AS MovieTitle, a.Name AS Auditorium, s.StartTime, s.BasePrice,
       COUNT(t.Id) AS TotalTicketsSold, ISNULL(SUM(t.Price), 0) AS TotalRevenue,
       (SELECT COUNT(*) FROM Ghe se WHERE se.AuditoriumId = s.AuditoriumId AND se.IsActive = 1) AS Capacity
FROM SuatChieu s
JOIN Phim m ON m.Id = s.MovieId
JOIN PhongChieu a ON a.Id = s.AuditoriumId
LEFT JOIN Ve t ON t.ShowtimeId = s.Id AND t.IsDeleted = 0 AND t.[Status] IN ('Paid','CheckedIn')
WHERE s.IsDeleted = 0
GROUP BY s.Id, m.Title, a.Name, s.StartTime, s.BasePrice, s.AuditoriumId;
GO

CREATE OR ALTER VIEW vw_DailyRevenue AS
SELECT CAST(s.StartTime AS DATE) AS ShowDate, COUNT(t.Id) AS TotalTickets, SUM(t.Price) AS TotalRevenue
FROM SuatChieu s JOIN Ve t ON t.ShowtimeId = s.Id AND t.IsDeleted = 0 AND t.[Status] IN ('Paid','CheckedIn')
WHERE s.IsDeleted = 0
GROUP BY CAST(s.StartTime AS DATE);
GO

CREATE OR ALTER VIEW vw_TicketDetail AS
SELECT t.Id AS TicketId, t.QrCode, t.[Status] AS TicketStatus, t.Price,
       r.Code AS ReservationCode, u.FullName, u.Email,
       m.Title AS MovieTitle, s.StartTime, a.Name AS Auditorium, se.SeatRow, se.SeatNumber, se.SeatTypeCode
FROM Ve t
JOIN DonDatVe r   ON r.Id = t.ReservationId
JOIN NguoiDung u  ON u.Id = r.UserId
JOIN SuatChieu s  ON s.Id = t.ShowtimeId
JOIN Phim m       ON m.Id = s.MovieId
JOIN PhongChieu a ON a.Id = s.AuditoriumId
JOIN Ghe se       ON se.Id = t.SeatId
WHERE t.IsDeleted = 0;
GO

-- ==========================================================================
-- 7. DỮ LIỆU MẪU (GIỮ NGUYÊN SỐ LƯỢNG BẢN GHI BẢN GỐC)
-- ==========================================================================
INSERT INTO VaiTro (Code, Name, [Description]) VALUES
('Admin',    N'Admin',    N'Quản trị hệ thống'),
('Manager',  N'Manager',  N'Quản lý rạp'),
('Staff',    N'Staff',    N'Nhân viên bán vé'),
('Customer', N'Customer', N'Khách hàng');

INSERT INTO LoaiGhe (Code, Name, PriceMultiplier) VALUES
('Normal', N'Ghế thường', 1.00), ('VIP', N'Ghế VIP', 1.30), ('Couple', N'Ghế đôi', 1.80);

INSERT INTO QuyTacGia (Name, DayType, FromHour, ToHour, Multiplier, Priority) VALUES
(N'Suất sáng ngày thường',  'Weekday', 0,  12, 0.80, 10),
(N'Suất chiều ngày thường', 'Weekday', 12, 18, 1.00, 10),
(N'Suất tối ngày thường',   'Weekday', 18, 24, 1.20, 10),
(N'Suất sáng cuối tuần',    'Weekend', 0,  12, 1.00, 20),
(N'Suất chiều cuối tuần',   'Weekend', 12, 18, 1.20, 20),
(N'Suất tối cuối tuần',     'Weekend', 18, 24, 1.40, 20);

INSERT INTO NguoiDung (FullName, Email, Phone, PasswordHash, RoleId) VALUES
(N'Admin Hệ Thống',   'admin@cinema.com',   '0900000001', 'hash_admin',   1),
(N'Quản Lý Rạp',      'manager@cinema.com', '0900000002', 'hash_manager', 2),
(N'Nhân Viên Bán Vé', 'staff@cinema.com',   '0900000003', 'hash_staff',   3);

INSERT INTO NguoiDung (FullName, Email, Phone, PasswordHash, RoleId)
SELECT N'Khách Hàng ' + CAST(N AS NVARCHAR(10)), 'user' + CAST(N AS VARCHAR(10)) + '@gmail.com',
       '09' + RIGHT('00000000' + CAST(N AS VARCHAR(10)), 8), 'hash_123456', 4
FROM BangSo WHERE N <= 200;

INSERT INTO NguoiDungVaiTro (UserId, RoleId) SELECT Id, RoleId FROM NguoiDung;

INSERT INTO Phim (Title, Genre, Duration, Rating, [Language], ReleaseDate) VALUES
(N'Lật Mặt 7',        N'Drama',     120, 'C13', N'Tiếng Việt', '2024-04-26'),
(N'Mai',              N'Romance',   130, 'C18', N'Tiếng Việt', '2024-02-10'),
(N'Godzilla x Kong',  N'Action',    115, 'C13', N'Tiếng Anh',  '2024-03-29'),
(N'Dune 2',           N'Sci-Fi',    166, 'C16', N'Tiếng Anh',  '2024-03-01'),
(N'Kung Fu Panda 4',  N'Animation',  94, 'P',   N'Tiếng Anh',  '2024-03-08'),
(N'Exhuma',           N'Horror',    134, 'C16', N'Tiếng Hàn',  '2024-03-15'),
(N'Deadpool 3',       N'Action',    120, 'C18', N'Tiếng Anh',  '2024-07-26'),
(N'Inside Out 2',     N'Animation', 100, 'P',   N'Tiếng Anh',  '2024-06-14'),
(N'Venom 3',          N'Action',    110, 'C13', N'Tiếng Anh',  '2024-10-25'),
(N'Avenger 5',        N'Sci-Fi',    150, 'C13', N'Tiếng Anh',  '2025-05-01'),
(N'Spider-Man 4',     N'Action',    140, 'P',   N'Tiếng Anh',  '2025-07-24'),
(N'Bố Già',           N'Drama',     128, 'C13', N'Tiếng Việt', '2021-03-12'),
(N'Nhà Bà Nữ',        N'Drama',     115, 'C16', N'Tiếng Việt', '2023-01-22'),
(N'Mắt Biếc',         N'Romance',   110, 'C13', N'Tiếng Việt', '2019-12-20'),
(N'Quật Mộ Trùng Ma', N'Horror',    130, 'C16', N'Tiếng Hàn',  '2024-03-15');

INSERT INTO PhongChieu (Name, TotalSeats)
SELECT N'Phòng Chiếu Số ' + CAST(N AS NVARCHAR(10)), 100 FROM BangSo WHERE N <= 15;

INSERT INTO Ghe (AuditoriumId, SeatRow, SeatNumber, SeatTypeCode)
SELECT a.Id, r.RowLabel, n.N,
       CASE WHEN r.RowLabel = 'J' THEN 'Couple' WHEN r.RowLabel IN ('G','H','I') THEN 'VIP' ELSE 'Normal' END
FROM PhongChieu a
CROSS JOIN (VALUES ('A'),('B'),('C'),('D'),('E'),('F'),('G'),('H'),('I'),('J')) AS r(RowLabel)
CROSS JOIN (SELECT N FROM BangSo WHERE N <= 10) AS n;

INSERT INTO SuatChieu (MovieId, AuditoriumId, StartTime, EndTime, BasePrice)
SELECT m.Id, a.Id, st.StartTime, DATEADD(MINUTE, m.Duration + 15, st.StartTime), 90000
FROM PhongChieu a
CROSS APPLY (
    SELECT DATEADD(HOUR, h.Hr, DATEADD(DAY, d.N - 1, CAST(CAST(GETDATE() AS DATE) AS DATETIME2(0)))) AS StartTime,
           d.N AS DayNo, h.Slot
    FROM (SELECT N FROM BangSo WHERE N <= 7) d
    CROSS JOIN (VALUES (9,1),(13,2),(17,3),(21,4)) AS h(Hr, Slot)
) st
JOIN Phim m ON m.Id = ((a.Id + st.DayNo + st.Slot) % 15) + 1;

SELECT s.Id AS ShowtimeId, se.Id AS SeatId,
       ROW_NUMBER() OVER (PARTITION BY s.Id ORDER BY se.SeatRow, se.SeatNumber) AS Rn
INTO #Sold
FROM SuatChieu s JOIN Ghe se ON se.AuditoriumId = s.AuditoriumId
WHERE s.Id <= 100;
DELETE FROM #Sold WHERE Rn > 20;

CREATE TABLE #Res (ResId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(), ShowtimeId INT NOT NULL, GrpNo INT NOT NULL, UserId INT NOT NULL);
INSERT INTO #Res (ShowtimeId, GrpNo, UserId)
SELECT ShowtimeId, (Rn - 1) / 2, 4 + (ABS(CHECKSUM(ShowtimeId, (Rn - 1) / 2)) % 200)
FROM #Sold GROUP BY ShowtimeId, (Rn - 1) / 2;

INSERT INTO DonDatVe (Id, Code, UserId, ReservationTime, TotalAmount, [Status])
SELECT r.ResId,
       'RES' + RIGHT('0000000' + CAST(ROW_NUMBER() OVER (ORDER BY r.ShowtimeId, r.GrpNo) AS VARCHAR(10)), 7),
       r.UserId, DATEADD(DAY, -1, SYSUTCDATETIME()),
       (SELECT SUM(dbo.fn_TicketPrice(d.ShowtimeId, d.SeatId)) FROM #Sold d WHERE d.ShowtimeId = r.ShowtimeId AND (d.Rn - 1) / 2 = r.GrpNo),
       'Confirmed'
FROM #Res r;

INSERT INTO Ve (ReservationId, ShowtimeId, SeatId, Price, QrCode, [Status])
SELECT r.ResId, d.ShowtimeId, d.SeatId, dbo.fn_TicketPrice(d.ShowtimeId, d.SeatId),
       CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', CONVERT(VARCHAR(36), r.ResId) + '-' + CAST(d.SeatId AS VARCHAR(10))), 2),
       CASE WHEN d.Rn % 5 = 0 THEN 'CheckedIn' ELSE 'Paid' END
FROM #Sold d JOIN #Res r ON r.ShowtimeId = d.ShowtimeId AND r.GrpNo = (d.Rn - 1) / 2;

INSERT INTO ThanhToan (ReservationId, PaymentMethod, Amount, TransactionId, [Status])
SELECT r.Id,
       CASE ABS(CHECKSUM(r.Id)) % 4 WHEN 0 THEN 'VNPay' WHEN 1 THEN 'Momo' WHEN 2 THEN 'ZaloPay' ELSE 'Card' END,
       r.TotalAmount, 'TXN_' + REPLACE(CONVERT(VARCHAR(36), r.Id), '-', ''), 'Success'
FROM DonDatVe r;

INSERT INTO HoaDon (PaymentId, SubTotal, TaxAmount, TotalAmount, PdfUrl)
SELECT p.Id, p.Amount, ROUND(p.Amount * 0.08, 0), ROUND(p.Amount * 1.08, 0),
       '/exports/invoice_' + REPLACE(CONVERT(VARCHAR(36), p.Id), '-', '') + '.pdf'
FROM ThanhToan p;

DROP TABLE #Sold, #Res;
GO

-- Kiểm tra nhanh số lượng bản ghi
SELECT 'VaiTro'     AS TableName, COUNT(*) AS [Rows] FROM VaiTro
UNION ALL SELECT 'LoaiGhe',    COUNT(*) FROM LoaiGhe
UNION ALL SELECT 'QuyTacGia',  COUNT(*) FROM QuyTacGia
UNION ALL SELECT 'NguoiDung',  COUNT(*) FROM NguoiDung
UNION ALL SELECT 'Phim',       COUNT(*) FROM Phim
UNION ALL SELECT 'PhongChieu', COUNT(*) FROM PhongChieu
UNION ALL SELECT 'Ghe',        COUNT(*) FROM Ghe
UNION ALL SELECT 'SuatChieu',  COUNT(*) FROM SuatChieu
UNION ALL SELECT 'DonDatVe',   COUNT(*) FROM DonDatVe
UNION ALL SELECT 'Ve',         COUNT(*) FROM Ve
UNION ALL SELECT 'ThanhToan',  COUNT(*) FROM ThanhToan
UNION ALL SELECT 'HoaDon',     COUNT(*) FROM HoaDon;
GO

select * from NguoiDung;
SELECT TOP 5 Id, AuditoriumId, StartTime, [Status]
FROM SuatChieu
WHERE IsDeleted = 0 AND StartTime > SYSUTCDATETIME()
ORDER BY Id DESC;
SELECT TOP 2 Id AS TicketId, SeatId, QrCode, [Status]
FROM Ve WHERE ShowtimeId = 423 ORDER BY SeatId;
