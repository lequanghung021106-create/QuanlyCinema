# CinemaBooking (.NET 8 + SQL Server + Ocelot Gateway)

Hệ thống API quản lý rạp chiếu phim theo kiến trúc 3 lớp (`APICinema`, `Cinema.BLL`, `Cinema.DAL`, `Cinema.DTOs`), tích hợp Ocelot API Gateway, JWT RBAC (4 vai trò: `Admin`, `Manager`, `Staff`, `Customer`), `ApiKeyMiddleware`, MemoryCache/Redis, Serilog structured logging, Health Check và bộ kiểm thử xUnit (`Cinema.Tests`).

---

## 1. Chạy Local bằng Visual Studio + SSMS

### Bước 1: Khởi tạo cơ sở dữ liệu
1. Mở SQL Server Management Studio (SSMS) và kết nối vào `.\SQLEXPRESS` (hoặc instance SQL Server trên máy).
2. Mở file `Cinema Booking.sql` và nhấn **F5** để tạo database `QuanLyCinema`, toàn bộ bảng, trigger, function, stored procedure, view và dữ liệu mẫu.
3. Kiểm tra chuỗi kết nối `ConnectionStrings:DefaultConnection` trong `CinemaBooking/appsettings.json` khớp với tên SQL Server instance của bạn.

### Bước 2: Chạy ứng dụng
1. Mở `CinemaBooking.sln` bằng Visual Studio 2022.
2. Cấu hình **Multiple Startup Projects**: đặt `APICinema` và `Cinema.Gateway.Admin&Client` ở trạng thái **Start**.
3. Nhấn **F5** để khởi chạy:
   - **Core API Swagger:** `https://localhost:7210/swagger` (Header `ApiKey: 123456`)
   - **Core API Health Check:** `https://localhost:7210/health` (không cần `ApiKey` / JWT)
   - **Ocelot Gateway Swagger:** `https://localhost:7157/swagger`
   - **Gateway Health Check:** `https://localhost:7157/health`

### Tài khoản mẫu đăng nhập (`POST /api/NguoiDung/login`)
- **Admin:** `admin@cinema.com` / `hash_admin`
- **Manager:** `manager@cinema.com` / `hash_manager`
- **Staff:** `staff@cinema.com` / `hash_staff`
- **Customer:** `user1@gmail.com` / `hash_123456`

---

## 2. Chạy bằng Docker Compose

### Bước 1: Build và khởi chạy các container
Tại thư mục gốc solution (nơi chứa `docker-compose.yml`), chạy:
```bash
docker compose up --build -d
```

### Bước 2: Nạp dữ liệu mẫu vào container `sqlserver` (chạy lần đầu)
File `Cinema Booking.sql` đã được mount sẵn vào `/docker-entrypoint-initdb.d/Cinema Booking.sql` trong container `cinema-sqlserver`. Chạy lệnh sau để khởi tạo DB `QuanLyCinema`:
```bash
docker exec -it cinema-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "Cinema@2026!" -C -i "/docker-entrypoint-initdb.d/Cinema Booking.sql"
```

### Bước 3: Kiểm tra dịch vụ
- **Core API Health:** `http://localhost:8080/health`
- **Core API Swagger:** `http://localhost:8080/swagger`
- **Gateway Health:** `http://localhost:8081/health`
- **Gateway Swagger:** `http://localhost:8081/swagger`

Dừng toàn bộ dịch vụ:
```bash
docker compose down
```

---

## 3. Chạy Unit Test, Integration Test & Code Coverage

Tại thư mục gốc solution:
```bash
# Chạy toàn bộ test (Unit Test BLL + Integration Test APICinema)
dotnet test CinemaBooking.sln

# Chạy test kèm thu thập báo cáo Code Coverage (Cobertura XML)
dotnet test CinemaBooking.sln --collect:"XPlat Code Coverage"
```
Báo cáo coverage sẽ được xuất trong thư mục `Cinema.Tests/TestResults/`.
