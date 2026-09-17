
IF DB_ID('QuanLyCinema') IS NULL
    CREATE DATABASE QuanLyCinema;
GO

USE QuanLyCinema;
GO

-- ==========================================================================
-- 1. DỌN DẸP (cho phép chạy lại script)
-- ==========================================================================
DROP VIEW IF EXISTS vw_RevenueByShowtime, vw_RevenueByMovie, vw_DailyRevenue,
                    vw_SeatMap, vw_TicketDetail;
GO
DROP PROCEDURE IF EXISTS sp_HoldSeats, sp_ConfirmPayment, sp_CheckInTicket,
                         sp_ReleaseExpiredHolds, sp_RefundTicket, sp_ChangeSeat,
                         sp_SearchMovies, sp_GetSeatMap, sp_ApiRateLimit_Check;
GO
DROP TRIGGER IF EXISTS trg_Showtimes_NoOverlap, trg_Movies_Audit, trg_Tickets_Audit;
GO
DROP FUNCTION IF EXISTS dbo.fn_TimeMultiplier, dbo.fn_TicketPrice;
GO
DROP TABLE IF EXISTS Invoices, Payments, TicketRefunds, Tickets, Reservations,
                     Showtimes, Seats, Auditoriums, Movies, PricingRules, SeatTypes,
                     Notifications, JobQueue, ApiRateLimits, AuditLogs,
                     RefreshTokens, PasswordResetTokens, UserRoles, Roles, Users,
                     Numbers;
GO
DROP TYPE IF EXISTS dbo.SeatIdList;
GO
DROP SEQUENCE IF EXISTS dbo.seq_InvoiceNo;
GO

-- ==========================================================================
-- 2. BẢNG TIỆN ÍCH & DANH MỤC
-- ==========================================================================

-- Bảng số (dùng để sinh dữ liệu mẫu nhanh)
CREATE TABLE Numbers (N INT NOT NULL PRIMARY KEY);
GO
INSERT INTO Numbers (N)
SELECT TOP (10000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL))
FROM sys.all_objects a CROSS JOIN sys.all_objects b;
GO

CREATE SEQUENCE dbo.seq_InvoiceNo AS INT START WITH 1 INCREMENT BY 1;
GO

-- ==========================================================================
-- 3. NGƯỜI DÙNG & PHÂN QUYỀN (RBAC >= 3 vai trò, 2FA, reset mật khẩu)
-- ==========================================================================
CREATE TABLE Users (
    Id              INT IDENTITY(1,1) CONSTRAINT PK_Users PRIMARY KEY,
    FullName        NVARCHAR(100)  NOT NULL,
    Email           VARCHAR(100)   NOT NULL,
    Phone           VARCHAR(20)    NULL,
    PasswordHash    VARCHAR(255)   NOT NULL,
    PasswordSalt    VARCHAR(255)   NULL,
    TwoFactorEnabled BIT           NOT NULL CONSTRAINT DF_Users_2FA DEFAULT 0,
    TwoFactorSecret VARCHAR(255)   NULL,
    IsActive        BIT            NOT NULL CONSTRAINT DF_Users_Active  DEFAULT 1,
    IsDeleted       BIT            NOT NULL CONSTRAINT DF_Users_Deleted DEFAULT 0, -- soft delete
    CreatedAt       DATETIME2(3)   NOT NULL CONSTRAINT DF_Users_Created DEFAULT SYSUTCDATETIME(),
    UpdatedAt       DATETIME2(3)   NULL,
    RowVer          ROWVERSION,                                                    -- versioning / optimistic lock
    CONSTRAINT UQ_Users_Email CHECK (Email LIKE '%_@_%._%')
);
-- Email duy nhất nhưng vẫn cho phép soft-delete trùng email cũ
CREATE UNIQUE INDEX UX_Users_Email ON Users(Email) WHERE IsDeleted = 0;
GO

CREATE TABLE Roles (
    Id       INT IDENTITY(1,1) CONSTRAINT PK_Roles PRIMARY KEY,
    Code     VARCHAR(20)   NOT NULL CONSTRAINT UQ_Roles_Code UNIQUE,
    Name     NVARCHAR(100) NOT NULL
);

CREATE TABLE UserRoles (
    UserId INT NOT NULL CONSTRAINT FK_UserRoles_User REFERENCES Users(Id),
    RoleId INT NOT NULL CONSTRAINT FK_UserRoles_Role REFERENCES Roles(Id),
    CONSTRAINT PK_UserRoles PRIMARY KEY (UserId, RoleId)
);

CREATE TABLE RefreshTokens (
    Id        BIGINT IDENTITY(1,1) CONSTRAINT PK_RefreshTokens PRIMARY KEY,
    UserId    INT NOT NULL CONSTRAINT FK_RefreshTokens_User REFERENCES Users(Id),
    Token     VARCHAR(255) NOT NULL CONSTRAINT UQ_RefreshTokens UNIQUE,
    ExpiresAt DATETIME2(0) NOT NULL,
    RevokedAt DATETIME2(0) NULL,
    CreatedAt DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE PasswordResetTokens (
    Id        BIGINT IDENTITY(1,1) CONSTRAINT PK_PwdReset PRIMARY KEY,
    UserId    INT NOT NULL CONSTRAINT FK_PwdReset_User REFERENCES Users(Id),
    Token     VARCHAR(255) NOT NULL CONSTRAINT UQ_PwdReset UNIQUE,
    ExpiresAt DATETIME2(0) NOT NULL,
    UsedAt    DATETIME2(0) NULL
);
GO

-- ==========================================================================
-- 4. PHIM - PHÒNG CHIẾU - GHẾ - SUẤT CHIẾU
-- ==========================================================================
CREATE TABLE Movies (
    Id          INT IDENTITY(1,1) CONSTRAINT PK_Movies PRIMARY KEY,
    Title       NVARCHAR(255) NOT NULL,
    Genre       NVARCHAR(100) NULL,
    Duration    INT           NOT NULL CONSTRAINT CK_Movies_Duration CHECK (Duration BETWEEN 1 AND 600),
    Rating      VARCHAR(10)   NULL CONSTRAINT CK_Movies_Rating CHECK (Rating IN ('P','K','T13','T16','T18','C13','C16','C18')),
    [Language]  NVARCHAR(50)  NULL,
    ReleaseDate DATE          NULL,
    PosterUrl   VARCHAR(255)  NULL,
    [Status]    VARCHAR(20)   NOT NULL CONSTRAINT DF_Movies_Status DEFAULT 'Showing'
                CONSTRAINT CK_Movies_Status CHECK ([Status] IN ('ComingSoon','Showing','Ended')),
    IsDeleted   BIT           NOT NULL CONSTRAINT DF_Movies_Deleted DEFAULT 0,
    CreatedAt   DATETIME2(3)  NOT NULL CONSTRAINT DF_Movies_Created DEFAULT SYSUTCDATETIME(),
    UpdatedAt   DATETIME2(3)  NULL,
    RowVer      ROWVERSION
);
CREATE INDEX IX_Movies_Title ON Movies(Title) INCLUDE (Genre, Duration, Rating);
GO

CREATE TABLE Auditoriums (
    Id         INT IDENTITY(1,1) CONSTRAINT PK_Auditoriums PRIMARY KEY,
    Name       NVARCHAR(100) NOT NULL CONSTRAINT UQ_Auditoriums_Name UNIQUE,
    TotalSeats INT NOT NULL CONSTRAINT CK_Aud_TotalSeats CHECK (TotalSeats > 0),
    IsDeleted  BIT NOT NULL CONSTRAINT DF_Aud_Deleted DEFAULT 0,
    CreatedAt  DATETIME2(3) NOT NULL CONSTRAINT DF_Aud_Created DEFAULT SYSUTCDATETIME()
);

-- Loại ghế + hệ số giá (định giá theo ghế)
CREATE TABLE SeatTypes (
    Code            VARCHAR(20)   NOT NULL CONSTRAINT PK_SeatTypes PRIMARY KEY,
    Name            NVARCHAR(50)  NOT NULL,
    PriceMultiplier DECIMAL(5,2)  NOT NULL CONSTRAINT CK_SeatTypes_Mul CHECK (PriceMultiplier > 0)
);

CREATE TABLE Seats (
    Id           INT IDENTITY(1,1) CONSTRAINT PK_Seats PRIMARY KEY,
    AuditoriumId INT         NOT NULL CONSTRAINT FK_Seats_Auditorium REFERENCES Auditoriums(Id),
    SeatRow      VARCHAR(5)  NOT NULL,
    SeatNumber   INT         NOT NULL CONSTRAINT CK_Seats_Number CHECK (SeatNumber > 0),
    SeatTypeCode VARCHAR(20) NOT NULL CONSTRAINT DF_Seats_Type DEFAULT 'Normal'
                 CONSTRAINT FK_Seats_SeatType REFERENCES SeatTypes(Code),
    IsActive     BIT NOT NULL CONSTRAINT DF_Seats_Active DEFAULT 1,
    CONSTRAINT UQ_Seats_Position UNIQUE (AuditoriumId, SeatRow, SeatNumber)  -- không trùng ghế trong 1 phòng
);
GO

-- Quy tắc giá theo khung giờ / ngày trong tuần (định giá theo giờ)
CREATE TABLE PricingRules (
    Id         INT IDENTITY(1,1) CONSTRAINT PK_PricingRules PRIMARY KEY,
    Name       NVARCHAR(100) NOT NULL,
    DayType    VARCHAR(10)   NOT NULL CONSTRAINT CK_Pricing_DayType CHECK (DayType IN ('Weekday','Weekend','All')),
    FromHour   INT NOT NULL CONSTRAINT CK_Pricing_From CHECK (FromHour BETWEEN 0 AND 23),
    ToHour     INT NOT NULL CONSTRAINT CK_Pricing_To   CHECK (ToHour   BETWEEN 1 AND 24),
    Multiplier DECIMAL(5,2) NOT NULL CONSTRAINT CK_Pricing_Mul CHECK (Multiplier > 0),
    Priority   INT NOT NULL CONSTRAINT DF_Pricing_Prio DEFAULT 0,
    IsActive   BIT NOT NULL CONSTRAINT DF_Pricing_Active DEFAULT 1,
    CONSTRAINT CK_Pricing_Range CHECK (ToHour > FromHour)
);
GO

CREATE TABLE Showtimes (
    Id           INT IDENTITY(1,1) CONSTRAINT PK_Showtimes PRIMARY KEY,
    MovieId      INT NOT NULL CONSTRAINT FK_Showtimes_Movie      REFERENCES Movies(Id),
    AuditoriumId INT NOT NULL CONSTRAINT FK_Showtimes_Auditorium REFERENCES Auditoriums(Id),
    StartTime    DATETIME2(0) NOT NULL,
    EndTime      DATETIME2(0) NOT NULL,   -- StartTime + thời lượng + thời gian dọn phòng
    BasePrice    DECIMAL(18,2) NOT NULL CONSTRAINT CK_Showtimes_Price CHECK (BasePrice >= 0),
    [Status]     VARCHAR(20) NOT NULL CONSTRAINT DF_Showtimes_Status DEFAULT 'Open'
                 CONSTRAINT CK_Showtimes_Status CHECK ([Status] IN ('Open','Closed','Cancelled')),
    IsDeleted    BIT NOT NULL CONSTRAINT DF_Showtimes_Deleted DEFAULT 0,
    CreatedAt    DATETIME2(3) NOT NULL CONSTRAINT DF_Showtimes_Created DEFAULT SYSUTCDATETIME(),
    RowVer       ROWVERSION,
    CONSTRAINT CK_Showtimes_Time CHECK (EndTime > StartTime)
);
CREATE INDEX IX_Showtimes_Movie_Start ON Showtimes(MovieId, StartTime);
CREATE INDEX IX_Showtimes_Aud_Start   ON Showtimes(AuditoriumId, StartTime) INCLUDE (EndTime);
GO

-- Chặn xếp 2 suất chiếu trùng giờ trong cùng 1 phòng
CREATE OR ALTER TRIGGER trg_Showtimes_NoOverlap
ON Showtimes AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1
        FROM inserted i
        JOIN Showtimes s ON s.AuditoriumId = i.AuditoriumId
                        AND s.Id <> i.Id
                        AND s.IsDeleted = 0
                        AND s.[Status] <> 'Cancelled'
        WHERE i.IsDeleted = 0
          AND i.StartTime < s.EndTime
          AND s.StartTime < i.EndTime
    )
    BEGIN
        RAISERROR (N'Suat chieu bi trung gio trong cung mot phong chieu.', 16, 1);
        ROLLBACK TRANSACTION;
    END
END
GO

-- ==========================================================================
-- 5. ĐẶT VÉ - VÉ - THANH TOÁN - HOÁ ĐƠN
-- ==========================================================================
CREATE TABLE Reservations (
    Id              UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Res_Id DEFAULT NEWID()
                    CONSTRAINT PK_Reservations PRIMARY KEY NONCLUSTERED,
    Code            VARCHAR(20)   NOT NULL,           -- mã đơn hiển thị cho khách
    UserId          INT           NOT NULL CONSTRAINT FK_Res_User REFERENCES Users(Id),
    ReservationTime DATETIME2(3)  NOT NULL CONSTRAINT DF_Res_Time DEFAULT SYSUTCDATETIME(),
    ExpiresAt       DATETIME2(0)  NULL,               -- hạn giữ ghế tạm thời
    TotalAmount     DECIMAL(18,2) NOT NULL CONSTRAINT CK_Res_Total CHECK (TotalAmount >= 0),
    [Status]        VARCHAR(20)   NOT NULL CONSTRAINT DF_Res_Status DEFAULT 'Pending'
                    CONSTRAINT CK_Res_Status CHECK ([Status] IN ('Pending','Confirmed','Cancelled','Expired','Refunded')),
    IsDeleted       BIT NOT NULL CONSTRAINT DF_Res_Deleted DEFAULT 0,
    RowVer          ROWVERSION
);
CREATE UNIQUE INDEX UX_Res_Code ON Reservations(Code);
CREATE INDEX IX_Res_User   ON Reservations(UserId, ReservationTime DESC);
CREATE INDEX IX_Res_Status ON Reservations([Status], ExpiresAt);
GO

CREATE TABLE Tickets (
    Id            UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Tickets_Id DEFAULT NEWID()
                  CONSTRAINT PK_Tickets PRIMARY KEY NONCLUSTERED,
    ReservationId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Tickets_Res      REFERENCES Reservations(Id),
    ShowtimeId    INT NOT NULL CONSTRAINT FK_Tickets_Showtime REFERENCES Showtimes(Id),
    SeatId        INT NOT NULL CONSTRAINT FK_Tickets_Seat     REFERENCES Seats(Id),
    Price         DECIMAL(18,2) NOT NULL CONSTRAINT CK_Tickets_Price CHECK (Price >= 0),
    QrCode        VARCHAR(64)  NULL,
    HoldExpiresAt DATETIME2(0) NULL,
    CheckedInAt   DATETIME2(0) NULL,
    [Status]      VARCHAR(20) NOT NULL CONSTRAINT DF_Tickets_Status DEFAULT 'Holding'
                  CONSTRAINT CK_Tickets_Status CHECK ([Status] IN ('Holding','Paid','CheckedIn','Cancelled','Expired','Refunded')),
    CreatedAt     DATETIME2(3) NOT NULL CONSTRAINT DF_Tickets_Created DEFAULT SYSUTCDATETIME(),
    RowVer        ROWVERSION
);
/* QUAN TRỌNG: unique có điều kiện.
   Chỉ chặn trùng ghế với vé còn hiệu lực; vé đã huỷ/hết hạn thì ghế được bán lại. */
CREATE UNIQUE INDEX UX_Tickets_Showtime_Seat
    ON Tickets(ShowtimeId, SeatId)
    WHERE [Status] IN ('Holding','Paid','CheckedIn');
CREATE UNIQUE INDEX UX_Tickets_Qr ON Tickets(QrCode) WHERE QrCode IS NOT NULL;
CREATE INDEX IX_Tickets_Res ON Tickets(ReservationId);
CREATE INDEX IX_Tickets_Showtime_Status ON Tickets(ShowtimeId, [Status]) INCLUDE (Price);
GO

CREATE TABLE Payments (
    Id            UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Pay_Id DEFAULT NEWID()
                  CONSTRAINT PK_Payments PRIMARY KEY NONCLUSTERED,
    ReservationId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Pay_Res REFERENCES Reservations(Id),
    PaymentMethod VARCHAR(50) NOT NULL CONSTRAINT CK_Pay_Method CHECK (PaymentMethod IN ('VNPay','Momo','ZaloPay','Cash','Card')),
    PaymentDate   DATETIME2(3) NOT NULL CONSTRAINT DF_Pay_Date DEFAULT SYSUTCDATETIME(),
    Amount        DECIMAL(18,2) NOT NULL CONSTRAINT CK_Pay_Amount CHECK (Amount >= 0),
    TransactionId VARCHAR(100) NULL,
    [Status]      VARCHAR(20) NOT NULL CONSTRAINT DF_Pay_Status DEFAULT 'Success'
                  CONSTRAINT CK_Pay_Status CHECK ([Status] IN ('Pending','Success','Failed','Refunded'))
);
CREATE UNIQUE INDEX UX_Pay_Txn ON Payments(TransactionId) WHERE TransactionId IS NOT NULL;
-- Mỗi đơn chỉ có tối đa 1 giao dịch thành công
CREATE UNIQUE INDEX UX_Pay_Res_Success ON Payments(ReservationId) WHERE [Status] = 'Success';
GO

CREATE TABLE Invoices (
    Id          UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Inv_Id DEFAULT NEWID()
                CONSTRAINT PK_Invoices PRIMARY KEY NONCLUSTERED,
    InvoiceNo   VARCHAR(20) NOT NULL CONSTRAINT DF_Inv_No
                DEFAULT ('INV' + RIGHT('0000000' + CAST(NEXT VALUE FOR dbo.seq_InvoiceNo AS VARCHAR(10)), 7)),
    PaymentId   UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Inv_Pay REFERENCES Payments(Id),
    InvoiceDate DATETIME2(3) NOT NULL CONSTRAINT DF_Inv_Date DEFAULT SYSUTCDATETIME(),
    SubTotal    DECIMAL(18,2) NOT NULL CONSTRAINT CK_Inv_Sub CHECK (SubTotal >= 0),
    TaxAmount   DECIMAL(18,2) NOT NULL CONSTRAINT DF_Inv_Tax DEFAULT 0,
    TotalAmount DECIMAL(18,2) NOT NULL CONSTRAINT CK_Inv_Total CHECK (TotalAmount >= 0),
    PdfUrl      VARCHAR(255) NULL
);
CREATE UNIQUE INDEX UX_Inv_No  ON Invoices(InvoiceNo);
CREATE UNIQUE INDEX UX_Inv_Pay ON Invoices(PaymentId);
GO

-- Hoàn / đổi vé theo chính sách
CREATE TABLE TicketRefunds (
    Id         BIGINT IDENTITY(1,1) CONSTRAINT PK_Refunds PRIMARY KEY,
    TicketId   UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Refunds_Ticket REFERENCES Tickets(Id),
    RefundRate DECIMAL(5,2)  NOT NULL,
    Amount     DECIMAL(18,2) NOT NULL,
    Reason     NVARCHAR(255) NULL,
    CreatedBy  INT NULL CONSTRAINT FK_Refunds_User REFERENCES Users(Id),
    CreatedAt  DATETIME2(3) NOT NULL CONSTRAINT DF_Refunds_Created DEFAULT SYSUTCDATETIME()
);
GO

-- ==========================================================================
-- 6. AUDIT LOG - THÔNG BÁO - HÀNG ĐỢI JOB - RATE LIMIT
-- ==========================================================================
CREATE TABLE AuditLogs (
    Id        BIGINT IDENTITY(1,1) CONSTRAINT PK_AuditLogs PRIMARY KEY,
    TableName SYSNAME        NOT NULL,
    RecordId  NVARCHAR(64)   NOT NULL,
    [Action]  VARCHAR(20)    NOT NULL CHECK ([Action] IN ('INSERT','UPDATE','DELETE')),
    ChangedBy INT            NULL,
    ChangedAt DATETIME2(3)   NOT NULL CONSTRAINT DF_Audit_At DEFAULT SYSUTCDATETIME(),
    OldData   NVARCHAR(MAX)  NULL,
    NewData   NVARCHAR(MAX)  NULL
);
CREATE INDEX IX_Audit_Table ON AuditLogs(TableName, RecordId, ChangedAt DESC);

CREATE TABLE Notifications (
    Id        BIGINT IDENTITY(1,1) CONSTRAINT PK_Notifications PRIMARY KEY,
    UserId    INT NOT NULL CONSTRAINT FK_Notif_User REFERENCES Users(Id),
    Channel   VARCHAR(20)   NOT NULL CHECK (Channel IN ('Email','InApp','SMS')),
    Title     NVARCHAR(200) NOT NULL,
    Content   NVARCHAR(MAX) NULL,
    IsRead    BIT NOT NULL CONSTRAINT DF_Notif_Read DEFAULT 0,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Notif_Created DEFAULT SYSUTCDATETIME()
);

CREATE TABLE JobQueue (
    Id          BIGINT IDENTITY(1,1) CONSTRAINT PK_JobQueue PRIMARY KEY,
    JobType     VARCHAR(50) NOT NULL,       -- SendMail / ExportPdf / ExportReport
    Payload     NVARCHAR(MAX) NULL,
    [Status]    VARCHAR(20) NOT NULL CONSTRAINT DF_Job_Status DEFAULT 'Queued'
                CHECK ([Status] IN ('Queued','Running','Done','Failed')),
    RetryCount  INT NOT NULL CONSTRAINT DF_Job_Retry DEFAULT 0,
    LastError   NVARCHAR(MAX) NULL,
    CreatedAt   DATETIME2(3) NOT NULL CONSTRAINT DF_Job_Created DEFAULT SYSUTCDATETIME(),
    ProcessedAt DATETIME2(3) NULL
);
CREATE INDEX IX_Job_Status ON JobQueue([Status], CreatedAt);

CREATE TABLE ApiRateLimits (
    Id          BIGINT IDENTITY(1,1) CONSTRAINT PK_RateLimit PRIMARY KEY,
    ClientKey   VARCHAR(100) NOT NULL,      -- userId hoặc IP
    Endpoint    VARCHAR(100) NOT NULL,
    WindowStart DATETIME2(0) NOT NULL,
    HitCount    INT NOT NULL CONSTRAINT DF_Rate_Hit DEFAULT 1,
    CONSTRAINT UQ_RateLimit UNIQUE (ClientKey, Endpoint, WindowStart)
);
GO

-- Trigger audit mẫu (áp dụng tương tự cho các bảng nhạy cảm khác)
CREATE OR ALTER TRIGGER trg_Movies_Audit
ON Movies AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO AuditLogs (TableName, RecordId, [Action], NewData)
    SELECT 'Movies', CAST(i.Id AS NVARCHAR(64)),
           CASE WHEN EXISTS (SELECT 1 FROM deleted d WHERE d.Id = i.Id) THEN 'UPDATE' ELSE 'INSERT' END,
           (SELECT m.* FROM Movies m WHERE m.Id = i.Id FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)
    FROM inserted i;

    INSERT INTO AuditLogs (TableName, RecordId, [Action], OldData)
    SELECT 'Movies', CAST(d.Id AS NVARCHAR(64)), 'DELETE', NULL
    FROM deleted d
    WHERE NOT EXISTS (SELECT 1 FROM inserted i WHERE i.Id = d.Id);
END
GO

-- ==========================================================================
-- 7. HÀM TÍNH GIÁ (theo giờ + loại ghế)
-- ==========================================================================
CREATE OR ALTER FUNCTION dbo.fn_TimeMultiplier (@StartTime DATETIME2(0))
RETURNS DECIMAL(5,2)
AS
BEGIN
    -- 1900-01-01 là thứ Hai => 1=Mon ... 7=Sun (không phụ thuộc SET DATEFIRST)
    DECLARE @dow INT = (DATEDIFF(DAY, '19000101', @StartTime) % 7) + 1;
    DECLARE @dayType VARCHAR(10) = CASE WHEN @dow >= 6 THEN 'Weekend' ELSE 'Weekday' END;
    DECLARE @h INT = DATEPART(HOUR, @StartTime);
    DECLARE @m DECIMAL(5,2);

    SELECT TOP (1) @m = Multiplier
    FROM PricingRules
    WHERE IsActive = 1
      AND (DayType = @dayType OR DayType = 'All')
      AND @h >= FromHour AND @h < ToHour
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
    FROM Showtimes st
    JOIN Seats se      ON se.Id = @SeatId
    JOIN SeatTypes sty ON sty.Code = se.SeatTypeCode
    WHERE st.Id = @ShowtimeId;
    RETURN ISNULL(@price, 0);
END
GO

-- ==========================================================================
-- 8. STORED PROCEDURES NGHIỆP VỤ
-- ==========================================================================
CREATE TYPE dbo.SeatIdList AS TABLE (SeatId INT NOT NULL PRIMARY KEY);
GO

/* 8.1 Giữ ghế tạm thời (chống đặt trùng ghế, xử lý đồng thời cao) --------- */
CREATE OR ALTER PROCEDURE sp_HoldSeats
    @UserId        INT,
    @ShowtimeId    INT,
    @Seats         dbo.SeatIdList READONLY,
    @HoldMinutes   INT = 10,
    @ReservationId UNIQUEIDENTIFIER OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- Giải phóng các ghế giữ quá hạn trước khi kiểm tra
    EXEC sp_ReleaseExpiredHolds;

    DECLARE @AudId INT, @Start DATETIME2(0), @Status VARCHAR(20);
    SELECT @AudId = AuditoriumId, @Start = StartTime, @Status = [Status]
    FROM Showtimes WHERE Id = @ShowtimeId AND IsDeleted = 0;

    IF @AudId IS NULL         THROW 50010, N'Suat chieu khong ton tai.', 1;
    IF @Status <> 'Open'      THROW 50011, N'Suat chieu da dong hoac bi huy.', 1;
    IF @Start <= SYSUTCDATETIME() THROW 50012, N'Suat chieu da bat dau, khong the dat ve.', 1;
    IF NOT EXISTS (SELECT 1 FROM @Seats) THROW 50013, N'Chua chon ghe.', 1;

    -- Ghế phải thuộc đúng phòng của suất chiếu và đang hoạt động
    IF EXISTS (
        SELECT 1 FROM @Seats x
        LEFT JOIN Seats s ON s.Id = x.SeatId AND s.AuditoriumId = @AudId AND s.IsActive = 1
        WHERE s.Id IS NULL
    )
        THROW 50014, N'Ghe khong hop le voi phong chieu cua suat nay.', 1;

    BEGIN TRY
        BEGIN TRAN;

        -- Khoá phạm vi để 2 request đồng thời không cùng chen vào 1 ghế
        IF EXISTS (
            SELECT 1
            FROM Tickets t WITH (UPDLOCK, HOLDLOCK)
            JOIN @Seats x ON x.SeatId = t.SeatId
            WHERE t.ShowtimeId = @ShowtimeId
              AND t.[Status] IN ('Holding','Paid','CheckedIn')
        )
            THROW 50001, N'Ghe da co nguoi dat. Vui long chon ghe khac!', 1;

        DECLARE @Total DECIMAL(18,2) =
            (SELECT SUM(dbo.fn_TicketPrice(@ShowtimeId, x.SeatId)) FROM @Seats x);

        SET @ReservationId = NEWID();
        DECLARE @Expire DATETIME2(0) = DATEADD(MINUTE, @HoldMinutes, SYSUTCDATETIME());

        INSERT INTO Reservations (Id, Code, UserId, ExpiresAt, TotalAmount, [Status])
        VALUES (@ReservationId,
                'RES' + RIGHT(REPLACE(CONVERT(VARCHAR(36), @ReservationId), '-', ''), 10),
                @UserId, @Expire, @Total, 'Pending');

        INSERT INTO Tickets (ReservationId, ShowtimeId, SeatId, Price, HoldExpiresAt, [Status])
        SELECT @ReservationId, @ShowtimeId, x.SeatId,
               dbo.fn_TicketPrice(@ShowtimeId, x.SeatId), @Expire, 'Holding'
        FROM @Seats x;

        COMMIT TRAN;

        SELECT @ReservationId AS ReservationId, @Total AS TotalAmount, @Expire AS ExpiresAt;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;   -- luôn kiểm tra trước khi rollback
        THROW;                              -- giữ nguyên lỗi gốc để tầng API xử lý
    END CATCH
END
GO

/* 8.2 Nhả ghế giữ quá hạn (chạy định kỳ bằng job) ------------------------- */
CREATE OR ALTER PROCEDURE sp_ReleaseExpiredHolds
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE t SET t.[Status] = 'Expired'
    FROM Tickets t
    JOIN Reservations r ON r.Id = t.ReservationId
    WHERE t.[Status] = 'Holding'
      AND t.HoldExpiresAt IS NOT NULL
      AND t.HoldExpiresAt < SYSUTCDATETIME();

    UPDATE r SET r.[Status] = 'Expired'
    FROM Reservations r
    WHERE r.[Status] = 'Pending'
      AND r.ExpiresAt IS NOT NULL
      AND r.ExpiresAt < SYSUTCDATETIME();
END
GO

/* 8.3 Xác nhận thanh toán -> sinh vé, QR, hoá đơn ------------------------- */
CREATE OR ALTER PROCEDURE sp_ConfirmPayment
    @ReservationId UNIQUEIDENTIFIER,
    @PaymentMethod VARCHAR(50),
    @TransactionId VARCHAR(100),
    @TaxRate       DECIMAL(5,2) = 0.08
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRAN;

        DECLARE @Status VARCHAR(20), @Amount DECIMAL(18,2), @Expire DATETIME2(0);
        SELECT @Status = [Status], @Amount = TotalAmount, @Expire = ExpiresAt
        FROM Reservations WITH (UPDLOCK, ROWLOCK)
        WHERE Id = @ReservationId;

        IF @Status IS NULL          THROW 50020, N'Don dat ve khong ton tai.', 1;
        IF @Status = 'Confirmed'    THROW 50021, N'Don nay da thanh toan roi.', 1;
        IF @Status <> 'Pending'     THROW 50022, N'Don khong o trang thai cho thanh toan.', 1;
        IF @Expire < SYSUTCDATETIME() THROW 50023, N'Don da het han giu ghe.', 1;

        DECLARE @PaymentId UNIQUEIDENTIFIER = NEWID();
        INSERT INTO Payments (Id, ReservationId, PaymentMethod, Amount, TransactionId, [Status])
        VALUES (@PaymentId, @ReservationId, @PaymentMethod, @Amount, @TransactionId, 'Success');

        UPDATE Tickets
        SET [Status]      = 'Paid',
            HoldExpiresAt = NULL,
            QrCode        = CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', CONVERT(VARCHAR(36), Id)), 2)
        WHERE ReservationId = @ReservationId AND [Status] = 'Holding';

        UPDATE Reservations SET [Status] = 'Confirmed', ExpiresAt = NULL
        WHERE Id = @ReservationId;

        DECLARE @Tax DECIMAL(18,2) = ROUND(@Amount * @TaxRate, 0);
        INSERT INTO Invoices (PaymentId, SubTotal, TaxAmount, TotalAmount, PdfUrl)
        VALUES (@PaymentId, @Amount, @Tax, @Amount + @Tax, NULL);

        -- Đẩy job gửi mail + xuất PDF (tác vụ lâu, chạy nền)
        INSERT INTO JobQueue (JobType, Payload)
        VALUES ('ExportInvoicePdf', CONCAT('{"reservationId":"', CONVERT(VARCHAR(36), @ReservationId), '"}')),
               ('SendMail',         CONCAT('{"reservationId":"', CONVERT(VARCHAR(36), @ReservationId), '","template":"booking_success"}'));

        COMMIT TRAN;

        SELECT i.InvoiceNo, i.TotalAmount, p.Id AS PaymentId
        FROM Invoices i JOIN Payments p ON p.Id = i.PaymentId
        WHERE p.Id = @PaymentId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        THROW;
    END CATCH
END
GO

/* 8.4 Check-in bằng QR code ---------------------------------------------- */
CREATE OR ALTER PROCEDURE sp_CheckInTicket
    @QrCode VARCHAR(64)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @TicketId UNIQUEIDENTIFIER, @Status VARCHAR(20), @Start DATETIME2(0);

    SELECT @TicketId = t.Id, @Status = t.[Status], @Start = s.StartTime
    FROM Tickets t JOIN Showtimes s ON s.Id = t.ShowtimeId
    WHERE t.QrCode = @QrCode;

    IF @TicketId IS NULL
    BEGIN
        SELECT 0 AS Success, N'Vé không tồn tại!' AS [Message]; RETURN;
    END
    IF @Status = 'CheckedIn'
    BEGIN
        SELECT 0 AS Success, N'Vé này đã được check-in trước đó!' AS [Message]; RETURN;
    END
    IF @Status <> 'Paid'
    BEGIN
        SELECT 0 AS Success, N'Vé chưa thanh toán hoặc đã bị huỷ!' AS [Message]; RETURN;
    END
    IF @Start < DATEADD(MINUTE, -30, SYSUTCDATETIME())
    BEGIN
        SELECT 0 AS Success, N'Suất chiếu đã bắt đầu quá lâu, vé không còn hiệu lực!' AS [Message]; RETURN;
    END

    UPDATE Tickets SET [Status] = 'CheckedIn', CheckedInAt = SYSUTCDATETIME() WHERE Id = @TicketId;
    SELECT 1 AS Success, N'Check-in thành công!' AS [Message], @TicketId AS TicketId;
END
GO

/* 8.5 Hoàn vé theo chính sách -------------------------------------------- */
CREATE OR ALTER PROCEDURE sp_RefundTicket
    @TicketId UNIQUEIDENTIFIER,
    @UserId   INT = NULL,
    @Reason   NVARCHAR(255) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRAN;
        DECLARE @Status VARCHAR(20), @Price DECIMAL(18,2), @Start DATETIME2(0), @Hours INT;

        SELECT @Status = t.[Status], @Price = t.Price, @Start = s.StartTime
        FROM Tickets t WITH (UPDLOCK) JOIN Showtimes s ON s.Id = t.ShowtimeId
        WHERE t.Id = @TicketId;

        IF @Status IS NULL     THROW 50030, N'Ve khong ton tai.', 1;
        IF @Status <> 'Paid'   THROW 50031, N'Chi hoan duoc ve da thanh toan va chua check-in.', 1;

        SET @Hours = DATEDIFF(HOUR, SYSUTCDATETIME(), @Start);
        -- Chính sách: >24h hoàn 100%, 2-24h hoàn 70%, <2h không hoàn
        DECLARE @Rate DECIMAL(5,2) =
            CASE WHEN @Hours >= 24 THEN 1.00 WHEN @Hours >= 2 THEN 0.70 ELSE 0.00 END;
        IF @Rate = 0 THROW 50032, N'Da qua han huy ve (duoi 2 gio truoc suat chieu).', 1;

        UPDATE Tickets SET [Status] = 'Refunded' WHERE Id = @TicketId;
        INSERT INTO TicketRefunds (TicketId, RefundRate, Amount, Reason, CreatedBy)
        VALUES (@TicketId, @Rate, ROUND(@Price * @Rate, 0), @Reason, @UserId);

        COMMIT TRAN;
        SELECT 1 AS Success, ROUND(@Price * @Rate, 0) AS RefundAmount, @Rate AS RefundRate;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        THROW;
    END CATCH
END
GO

/* 8.6 Đổi ghế (cùng suất chiếu) ------------------------------------------ */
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
        FROM Tickets t WITH (UPDLOCK) JOIN Showtimes s ON s.Id = t.ShowtimeId
        WHERE t.Id = @TicketId;

        IF @Status NOT IN ('Holding','Paid') THROW 50040, N'Ve khong the doi ghe.', 1;
        IF NOT EXISTS (SELECT 1 FROM Seats WHERE Id = @NewSeatId AND AuditoriumId = @AudId AND IsActive = 1)
            THROW 50041, N'Ghe moi khong thuoc phong chieu nay.', 1;
        IF EXISTS (SELECT 1 FROM Tickets WITH (UPDLOCK, HOLDLOCK)
                   WHERE ShowtimeId = @ShowtimeId AND SeatId = @NewSeatId
                     AND [Status] IN ('Holding','Paid','CheckedIn'))
            THROW 50042, N'Ghe moi da co nguoi dat.', 1;

        UPDATE Tickets
        SET SeatId = @NewSeatId, Price = dbo.fn_TicketPrice(@ShowtimeId, @NewSeatId)
        WHERE Id = @TicketId;

        COMMIT TRAN;
        SELECT 1 AS Success;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        THROW;
    END CATCH
END
GO

/* 8.7 Tìm kiếm - lọc - sắp xếp - phân trang danh mục phim ----------------- */
CREATE OR ALTER PROCEDURE sp_SearchMovies
    @Keyword  NVARCHAR(200) = NULL,
    @Genre    NVARCHAR(100) = NULL,
    @Rating   VARCHAR(10)   = NULL,
    @SortBy   VARCHAR(20)   = 'Title',   -- Title | Duration | ReleaseDate
    @SortDir  VARCHAR(4)    = 'ASC',
    @Page     INT = 1,
    @PageSize INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    IF @Page < 1 SET @Page = 1;
    IF @PageSize NOT BETWEEN 1 AND 100 SET @PageSize = 10;

    ;WITH F AS (
        SELECT Id, Title, Genre, Duration, Rating, ReleaseDate, [Status],
               TotalRows = COUNT(*) OVER ()
        FROM Movies
        WHERE IsDeleted = 0
          AND (@Keyword IS NULL OR Title LIKE N'%' + @Keyword + N'%')
          AND (@Genre   IS NULL OR Genre  = @Genre)
          AND (@Rating  IS NULL OR Rating = @Rating)
    )
    SELECT *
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

/* 8.8 Sơ đồ ghế của 1 suất chiếu ----------------------------------------- */
CREATE OR ALTER PROCEDURE sp_GetSeatMap
    @ShowtimeId INT
AS
BEGIN
    SET NOCOUNT ON;
    EXEC sp_ReleaseExpiredHolds;

    SELECT s.Id AS SeatId, s.SeatRow, s.SeatNumber, s.SeatTypeCode,
           dbo.fn_TicketPrice(@ShowtimeId, s.Id) AS Price,
           CASE WHEN t.Id IS NULL THEN 'Available'
                WHEN t.[Status] = 'Holding' THEN 'Holding'
                ELSE 'Sold' END AS SeatStatus
    FROM Showtimes st
    JOIN Seats s ON s.AuditoriumId = st.AuditoriumId AND s.IsActive = 1
    LEFT JOIN Tickets t ON t.ShowtimeId = st.Id AND t.SeatId = s.Id
                       AND t.[Status] IN ('Holding','Paid','CheckedIn')
    WHERE st.Id = @ShowtimeId
    ORDER BY s.SeatRow, s.SeatNumber;
END
GO

/* 8.9 Rate limit cho API đặt vé ------------------------------------------ */
CREATE OR ALTER PROCEDURE sp_ApiRateLimit_Check
    @ClientKey   VARCHAR(100),
    @Endpoint    VARCHAR(100),
    @MaxRequests INT = 30,
    @WindowSec   INT = 60
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Window DATETIME2(0) =
        DATEADD(SECOND, (DATEDIFF(SECOND, '20000101', SYSUTCDATETIME()) / @WindowSec) * @WindowSec, '20000101');

    MERGE ApiRateLimits AS tgt
    USING (SELECT @ClientKey AS K, @Endpoint AS E, @Window AS W) AS src
        ON tgt.ClientKey = src.K AND tgt.Endpoint = src.E AND tgt.WindowStart = src.W
    WHEN MATCHED THEN UPDATE SET HitCount = tgt.HitCount + 1
    WHEN NOT MATCHED THEN INSERT (ClientKey, Endpoint, WindowStart, HitCount) VALUES (src.K, src.E, src.W, 1);

    DECLARE @Hits INT = (SELECT HitCount FROM ApiRateLimits
                         WHERE ClientKey = @ClientKey AND Endpoint = @Endpoint AND WindowStart = @Window);

    SELECT CASE WHEN @Hits > @MaxRequests THEN 0 ELSE 1 END AS Allowed,
           @Hits AS HitCount, @MaxRequests AS [Limit];
END
GO

-- ==========================================================================
-- 9. VIEWS BÁO CÁO (dashboard doanh thu)
-- ==========================================================================
CREATE OR ALTER VIEW vw_RevenueByMovie AS
SELECT m.Id AS MovieId, m.Title AS MovieTitle, m.Genre,
       COUNT(t.Id)          AS TotalTicketsSold,
       ISNULL(SUM(t.Price), 0) AS TotalRevenue
FROM Movies m
LEFT JOIN Showtimes s ON s.MovieId = m.Id AND s.IsDeleted = 0
LEFT JOIN Tickets   t ON t.ShowtimeId = s.Id AND t.[Status] IN ('Paid','CheckedIn')
WHERE m.IsDeleted = 0
GROUP BY m.Id, m.Title, m.Genre;
GO

CREATE OR ALTER VIEW vw_RevenueByShowtime AS
SELECT s.Id AS ShowtimeId, m.Title AS MovieTitle, a.Name AS Auditorium,
       s.StartTime, s.BasePrice,
       COUNT(t.Id) AS TotalTicketsSold,
       ISNULL(SUM(t.Price), 0) AS TotalRevenue,
       (SELECT COUNT(*) FROM Seats se WHERE se.AuditoriumId = s.AuditoriumId AND se.IsActive = 1) AS Capacity
FROM Showtimes s
JOIN Movies      m ON m.Id = s.MovieId
JOIN Auditoriums a ON a.Id = s.AuditoriumId
LEFT JOIN Tickets t ON t.ShowtimeId = s.Id AND t.[Status] IN ('Paid','CheckedIn')
WHERE s.IsDeleted = 0
GROUP BY s.Id, m.Title, a.Name, s.StartTime, s.BasePrice, s.AuditoriumId;
GO

CREATE OR ALTER VIEW vw_DailyRevenue AS
SELECT CAST(s.StartTime AS DATE) AS ShowDate,
       COUNT(t.Id) AS TotalTickets,
       SUM(t.Price) AS TotalRevenue
FROM Showtimes s
JOIN Tickets t ON t.ShowtimeId = s.Id AND t.[Status] IN ('Paid','CheckedIn')
GROUP BY CAST(s.StartTime AS DATE);
GO

CREATE OR ALTER VIEW vw_TicketDetail AS
SELECT t.Id AS TicketId, t.QrCode, t.[Status] AS TicketStatus, t.Price,
       r.Code AS ReservationCode, u.FullName, u.Email,
       m.Title AS MovieTitle, s.StartTime, a.Name AS Auditorium,
       se.SeatRow, se.SeatNumber, se.SeatTypeCode
FROM Tickets t
JOIN Reservations r ON r.Id = t.ReservationId
JOIN Users u        ON u.Id = r.UserId
JOIN Showtimes s    ON s.Id = t.ShowtimeId
JOIN Movies m       ON m.Id = s.MovieId
JOIN Auditoriums a  ON a.Id = s.AuditoriumId
JOIN Seats se       ON se.Id = t.SeatId;
GO

-- ==========================================================================
-- 10. DỮ LIỆU MẪU (seed >= 2.000 bản ghi theo yêu cầu)
-- ==========================================================================

-- 10.1 Vai trò
INSERT INTO Roles (Code, Name) VALUES
('Admin', N'Quản trị hệ thống'),
('Manager', N'Quản lý rạp'),
('Staff', N'Nhân viên bán vé'),
('Customer', N'Khách hàng');

-- 10.2 Loại ghế & quy tắc giá
INSERT INTO SeatTypes (Code, Name, PriceMultiplier) VALUES
('Normal', N'Ghế thường', 1.00),
('VIP',    N'Ghế VIP',    1.30),
('Couple', N'Ghế đôi',    1.80);

INSERT INTO PricingRules (Name, DayType, FromHour, ToHour, Multiplier, Priority) VALUES
(N'Suất sáng ngày thường', 'Weekday', 0,  12, 0.80, 10),
(N'Suất chiều ngày thường','Weekday', 12, 18, 1.00, 10),
(N'Suất tối ngày thường',  'Weekday', 18, 24, 1.20, 10),
(N'Suất sáng cuối tuần',   'Weekend', 0,  12, 1.00, 20),
(N'Suất chiều cuối tuần',  'Weekend', 12, 18, 1.20, 20),
(N'Suất tối cuối tuần',    'Weekend', 18, 24, 1.40, 20);

-- 10.3 Người dùng (3 tài khoản hệ thống + 200 khách hàng)
INSERT INTO Users (FullName, Email, Phone, PasswordHash) VALUES
(N'Admin Hệ Thống',  'admin@cinema.com',   '0900000001', 'hash_admin'),
(N'Quản Lý Rạp',     'manager@cinema.com', '0900000002', 'hash_manager'),
(N'Nhân Viên Bán Vé','staff@cinema.com',   '0900000003', 'hash_staff');

INSERT INTO Users (FullName, Email, Phone, PasswordHash)
SELECT N'Khách Hàng ' + CAST(n.N AS NVARCHAR(10)),
       'user' + CAST(n.N AS VARCHAR(10)) + '@gmail.com',
       '09' + RIGHT('00000000' + CAST(n.N AS VARCHAR(10)), 8),
       'hash_123456'
FROM Numbers n WHERE n.N <= 200;

INSERT INTO UserRoles (UserId, RoleId)
SELECT u.Id, r.Id
FROM Users u
JOIN Roles r ON r.Code = CASE u.Email
                            WHEN 'admin@cinema.com'   THEN 'Admin'
                            WHEN 'manager@cinema.com' THEN 'Manager'
                            WHEN 'staff@cinema.com'   THEN 'Staff'
                            ELSE 'Customer' END;

-- 10.4 Phim
INSERT INTO Movies (Title, Genre, Duration, Rating, [Language], ReleaseDate) VALUES
(N'Lật Mặt 7',          N'Drama',     120, 'C13', N'Tiếng Việt', '2024-04-26'),
(N'Mai',                N'Romance',   130, 'C18', N'Tiếng Việt', '2024-02-10'),
(N'Godzilla x Kong',    N'Action',    115, 'C13', N'Tiếng Anh',  '2024-03-29'),
(N'Dune 2',             N'Sci-Fi',    166, 'C16', N'Tiếng Anh',  '2024-03-01'),
(N'Kung Fu Panda 4',    N'Animation',  94, 'P',   N'Tiếng Anh',  '2024-03-08'),
(N'Exhuma',             N'Horror',    134, 'C16', N'Tiếng Hàn',  '2024-03-15'),
(N'Deadpool 3',         N'Action',    120, 'C18', N'Tiếng Anh',  '2024-07-26'),
(N'Inside Out 2',       N'Animation', 100, 'P',   N'Tiếng Anh',  '2024-06-14'),
(N'Venom 3',            N'Action',    110, 'C13', N'Tiếng Anh',  '2024-10-25'),
(N'Avenger 5',          N'Sci-Fi',    150, 'C13', N'Tiếng Anh',  '2025-05-01'),
(N'Spider-Man 4',       N'Action',    140, 'P',   N'Tiếng Anh',  '2025-07-24'),
(N'Bố Già',             N'Drama',     128, 'C13', N'Tiếng Việt', '2021-03-12'),
(N'Nhà Bà Nữ',          N'Drama',     115, 'C16', N'Tiếng Việt', '2023-01-22'),
(N'Mắt Biếc',           N'Romance',   110, 'C13', N'Tiếng Việt', '2019-12-20'),
(N'Quật Mộ Trùng Ma',   N'Horror',    130, 'C16', N'Tiếng Hàn',  '2024-03-15');

-- 10.5 Phòng chiếu (15 phòng x 100 ghế)
INSERT INTO Auditoriums (Name, TotalSeats)
SELECT N'Phòng Chiếu Số ' + CAST(N AS NVARCHAR(10)), 100
FROM Numbers WHERE N <= 15;

-- 10.6 Ghế: 10 hàng A-J x 10 ghế cho mỗi phòng = 1.500 ghế
INSERT INTO Seats (AuditoriumId, SeatRow, SeatNumber, SeatTypeCode)
SELECT a.Id, r.RowLabel, n.N,
       CASE WHEN r.RowLabel = 'J' THEN 'Couple'
            WHEN r.RowLabel IN ('G','H','I') THEN 'VIP'
            ELSE 'Normal' END
FROM Auditoriums a
CROSS JOIN (VALUES ('A'),('B'),('C'),('D'),('E'),('F'),('G'),('H'),('I'),('J')) AS r(RowLabel)
CROSS JOIN (SELECT N FROM Numbers WHERE N <= 10) AS n;

-- 10.7 Suất chiếu: 15 phòng x 4 khung giờ x 7 ngày = 420 suất (không trùng giờ)
INSERT INTO Showtimes (MovieId, AuditoriumId, StartTime, EndTime, BasePrice)
SELECT m.Id,
       a.Id,
       st.StartTime,
       DATEADD(MINUTE, m.Duration + 15, st.StartTime),
       90000
FROM Auditoriums a
CROSS APPLY (
    SELECT DATEADD(HOUR, h.Hr,
             DATEADD(DAY, d.N - 1, CAST(CAST(GETDATE() AS DATE) AS DATETIME2(0)))) AS StartTime,
           d.N AS DayNo, h.Slot
    FROM (SELECT N FROM Numbers WHERE N <= 7) d
    CROSS JOIN (VALUES (9,1),(13,2),(17,3),(21,4)) AS h(Hr, Slot)
) st
JOIN Movies m ON m.Id = ((a.Id + st.DayNo + st.Slot) % 15) + 1;

-- 10.8 Vé đã bán: 100 suất đầu tiên x 20 ghế = 2.000 vé, gộp 2 vé/đơn = 1.000 đơn
SELECT s.Id AS ShowtimeId,
       se.Id AS SeatId,
       ROW_NUMBER() OVER (PARTITION BY s.Id ORDER BY se.SeatRow, se.SeatNumber) AS Rn
INTO #Sold
FROM Showtimes s
JOIN Seats se ON se.AuditoriumId = s.AuditoriumId
WHERE s.Id <= 100;

DELETE FROM #Sold WHERE Rn > 20;

CREATE TABLE #Res (
    ResId      UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(),
    ShowtimeId INT NOT NULL,
    GrpNo      INT NOT NULL,
    UserId     INT NOT NULL
);

INSERT INTO #Res (ShowtimeId, GrpNo, UserId)
SELECT ShowtimeId, (Rn - 1) / 2,
       4 + (ABS(CHECKSUM(ShowtimeId, (Rn - 1) / 2)) % 200)   -- khách hàng Id 4..203
FROM #Sold
GROUP BY ShowtimeId, (Rn - 1) / 2;

INSERT INTO Reservations (Id, Code, UserId, ReservationTime, TotalAmount, [Status])
SELECT r.ResId,
       'RES' + RIGHT('0000000' + CAST(ROW_NUMBER() OVER (ORDER BY r.ShowtimeId, r.GrpNo) AS VARCHAR(10)), 7),
       r.UserId,
       DATEADD(DAY, -1, SYSUTCDATETIME()),
       (SELECT SUM(dbo.fn_TicketPrice(d.ShowtimeId, d.SeatId))
        FROM #Sold d WHERE d.ShowtimeId = r.ShowtimeId AND (d.Rn - 1) / 2 = r.GrpNo),
       'Confirmed'
FROM #Res r;

INSERT INTO Tickets (ReservationId, ShowtimeId, SeatId, Price, QrCode, [Status])
SELECT r.ResId, d.ShowtimeId, d.SeatId,
       dbo.fn_TicketPrice(d.ShowtimeId, d.SeatId),
       CONVERT(VARCHAR(64), HASHBYTES('SHA2_256',
              CONVERT(VARCHAR(36), r.ResId) + '-' + CAST(d.SeatId AS VARCHAR(10))), 2),
       CASE WHEN d.Rn % 5 = 0 THEN 'CheckedIn' ELSE 'Paid' END
FROM #Sold d
JOIN #Res r ON r.ShowtimeId = d.ShowtimeId AND r.GrpNo = (d.Rn - 1) / 2;

INSERT INTO Payments (ReservationId, PaymentMethod, Amount, TransactionId, [Status])
SELECT r.Id,
       CASE ABS(CHECKSUM(r.Id)) % 4 WHEN 0 THEN 'VNPay' WHEN 1 THEN 'Momo'
                                    WHEN 2 THEN 'ZaloPay' ELSE 'Card' END,
       r.TotalAmount,
       'TXN_' + REPLACE(CONVERT(VARCHAR(36), r.Id), '-', ''),
       'Success'
FROM Reservations r;

INSERT INTO Invoices (PaymentId, SubTotal, TaxAmount, TotalAmount, PdfUrl)
SELECT p.Id, p.Amount, ROUND(p.Amount * 0.08, 0), ROUND(p.Amount * 1.08, 0),
       '/exports/invoice_' + REPLACE(CONVERT(VARCHAR(36), p.Id), '-', '') + '.pdf'
FROM Payments p;

DROP TABLE #Sold, #Res;
GO

-- ==========================================================================
-- 11. KIỂM TRA NHANH
-- ==========================================================================
SELECT 'Users' AS TableName, COUNT(*) AS Rows FROM Users
UNION ALL SELECT 'Movies',       COUNT(*) FROM Movies
UNION ALL SELECT 'Auditoriums',  COUNT(*) FROM Auditoriums
UNION ALL SELECT 'Seats',        COUNT(*) FROM Seats
UNION ALL SELECT 'Showtimes',    COUNT(*) FROM Showtimes
UNION ALL SELECT 'Reservations', COUNT(*) FROM Reservations
UNION ALL SELECT 'Tickets',      COUNT(*) FROM Tickets
UNION ALL SELECT 'Payments',     COUNT(*) FROM Payments
UNION ALL SELECT 'Invoices',     COUNT(*) FROM Invoices;
GO

-- Thử đặt ghế (ghế trống của suất 200)
/*
DECLARE @Seats dbo.SeatIdList, @ResId UNIQUEIDENTIFIER;
INSERT INTO @Seats (SeatId)
SELECT TOP 2 se.Id FROM Showtimes s
JOIN Seats se ON se.AuditoriumId = s.AuditoriumId
WHERE s.Id = 200;
EXEC sp_HoldSeats @UserId = 4, @ShowtimeId = 200, @Seats = @Seats, @ReservationId = @ResId OUTPUT;
EXEC sp_ConfirmPayment @ReservationId = @ResId, @PaymentMethod = 'VNPay', @TransactionId = 'DEMO_001';
SELECT TOP 5 * FROM vw_RevenueByMovie ORDER BY TotalRevenue DESC;
*/