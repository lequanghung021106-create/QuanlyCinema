using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Cinema.DAL;
using Cinema.DTOs;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Cinema.BLL
{
    public interface IHoaDonService
    {
        Task<bool> ThanhToanVeAsync(ThanhToanRequest request);
        Task<bool> KiemVeQrCodeAsync(KiemVeRequest request);
        byte[] InVePdf(Guid ticketId);
        Task<byte[]?> XuatVeHoaDonPdfAsync(Guid id);
    }

    public class HoaDonService : IHoaDonService
    {
        private readonly IHoaDonRepository _repo;
        private static readonly CultureInfo ViCulture = new("vi-VN");
        private static readonly string PrimaryFont = OperatingSystem.IsWindows() ? "Arial" : "DejaVu Sans";

        static HoaDonService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
            QuestPDF.Settings.UseSystemFonts = true;
            QuestPDF.Settings.ThrowOnMissingFontFamilies = false;
            QuestPDF.Settings.ThrowOnMissingTextGlyphs = false;
        }

        public HoaDonService(IHoaDonRepository repo) => _repo = repo;

        public Task<bool> ThanhToanVeAsync(ThanhToanRequest request) => _repo.ThanhToanVeAsync(request);
        public Task<bool> KiemVeQrCodeAsync(KiemVeRequest request) => _repo.KiemVeQrCodeAsync(request);

        public async Task<byte[]?> XuatVeHoaDonPdfAsync(Guid id)
        {
            var data = await _repo.LayThongTinInPdfAsync(id);
            if (data == null)
                return null;

            return RenderTicketInvoicePdf(data);
        }

        public byte[] InVePdf(Guid ticketId)
        {
            var fallback = new ThongTinInVeHoaDonDto
            {
                ReservationId = ticketId,
                ReservationCode = $"VE-{ticketId.ToString("N")[..8].ToUpperInvariant()}",
                CustomerName = "Khách hàng",
                CustomerEmail = "-",
                MovieTitle = "Vé xem phim Cinema Booking",
                AuditoriumName = "-",
                StartTime = DateTime.Now,
                EndTime = DateTime.Now.AddHours(2),
                PaymentMethod = "-",
                PaymentStatus = "Issued",
                ReservationStatus = "Confirmed",
                Tickets =
                {
                    new ChiTietVeInDto
                    {
                        TicketId = ticketId,
                        SeatCode = "-",
                        SeatType = "Normal",
                        Price = 0,
                        TicketStatus = "Paid",
                        QrCode = ticketId.ToString("N").ToUpperInvariant()
                    }
                }
            };

            return RenderTicketInvoicePdf(fallback);
        }

        private static byte[] RenderTicketInvoicePdf(ThongTinInVeHoaDonDto data)
        {
            string FormatMoney(decimal amount) => string.Format(ViCulture, "{0:N0} đ", amount);

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(28);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontFamily(PrimaryFont).FontSize(10).FontColor("#1F2937"));

                    // Header banner
                    page.Header().Background("#1B263B").Padding(16).Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("CINEMA BOOKING").FontSize(18).Bold().FontColor(Colors.White);
                            col.Item().PaddingTop(2).Text("VÉ ĐIỆN TỬ & HÓA ĐƠN THANH TOÁN").FontSize(11).FontColor("#CBD5E1");
                        });

                        row.ConstantItem(190).AlignRight().Column(col =>
                        {
                            col.Item().AlignRight().Text($"Mã đặt vé: {data.ReservationCode}").FontSize(10).Bold().FontColor("#FDE68A");
                            if (!string.IsNullOrWhiteSpace(data.InvoiceNo))
                            {
                                col.Item().AlignRight().PaddingTop(2).Text($"Số hóa đơn: {data.InvoiceNo}").FontSize(10).FontColor(Colors.White);
                            }
                            col.Item().AlignRight().PaddingTop(2).Text($"Ngày in: {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(8.5f).FontColor("#CBD5E1");
                        });
                    });

                    // Body
                    page.Content().PaddingVertical(14).Column(col =>
                    {
                        col.Spacing(14);

                        // Row 1: Thông tin khách hàng & Suất chiếu
                        col.Item().Row(row =>
                        {
                            row.Spacing(12);

                            row.RelativeItem().Border(1).BorderColor("#CBD5E1").Background("#F8FAFC").Padding(10).Column(c =>
                            {
                                c.Spacing(4);
                                c.Item().Text("THÔNG TIN KHÁCH HÀNG & THANH TOÁN").FontSize(10).Bold().FontColor("#1B263B");
                                c.Item().LineHorizontal(1).LineColor("#E2E8F0");
                                c.Item().Text($"Khách hàng: {data.CustomerName}");
                                c.Item().Text($"Email: {data.CustomerEmail}");
                                if (!string.IsNullOrWhiteSpace(data.CustomerPhone))
                                    c.Item().Text($"Điện thoại: {data.CustomerPhone}");
                                c.Item().Text($"Phương thức: {data.PaymentMethod}");
                                c.Item().Text($"Trạng thái thanh toán: {data.PaymentStatus}").Bold().FontColor("#0F766E");
                            });

                            row.RelativeItem().Border(1).BorderColor("#CBD5E1").Background("#F8FAFC").Padding(10).Column(c =>
                            {
                                c.Spacing(4);
                                c.Item().Text("THÔNG TIN SUẤT CHIẾU").FontSize(10).Bold().FontColor("#1B263B");
                                c.Item().LineHorizontal(1).LineColor("#E2E8F0");
                                c.Item().Text($"Phim: {data.MovieTitle}").Bold();
                                c.Item().Text($"Phòng chiếu: {data.AuditoriumName}");
                                c.Item().Text($"Bắt đầu: {data.StartTime:dd/MM/yyyy HH:mm}");
                                c.Item().Text($"Kết thúc: {data.EndTime:dd/MM/yyyy HH:mm}");
                                if (data.InvoiceDate.HasValue)
                                    c.Item().Text($"Ngày lập hóa đơn: {data.InvoiceDate.Value:dd/MM/yyyy HH:mm}");
                            });
                        });

                        // Row 2: Bảng danh sách ghế & giá vé
                        col.Item().Column(c =>
                        {
                            c.Spacing(6);
                            c.Item().Text($"CHI TIẾT VÉ & GHẾ ({data.Tickets.Count} vé)").FontSize(11).Bold().FontColor("#1B263B");

                            c.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.ConstantColumn(36);
                                    columns.RelativeColumn(1.2f);
                                    columns.RelativeColumn(1.5f);
                                    columns.RelativeColumn(1.5f);
                                    columns.RelativeColumn(1.8f);
                                });

                                table.Header(header =>
                                {
                                    static IContainer HeaderStyle(IContainer cell) =>
                                        cell.Background("#E2E8F0").BorderBottom(1).BorderColor("#94A3B8").Padding(6);

                                    header.Cell().Element(HeaderStyle).Text("STT").Bold();
                                    header.Cell().Element(HeaderStyle).Text("Ghế").Bold();
                                    header.Cell().Element(HeaderStyle).Text("Loại ghế").Bold();
                                    header.Cell().Element(HeaderStyle).Text("Trạng thái").Bold();
                                    header.Cell().Element(HeaderStyle).AlignRight().Text("Giá vé").Bold();
                                });

                                for (int i = 0; i < data.Tickets.Count; i++)
                                {
                                    var ticket = data.Tickets[i];
                                    var bg = i % 2 == 1 ? "#F8FAFC" : "#FFFFFF";

                                    IContainer CellStyle(IContainer cell) =>
                                        cell.Background(bg).BorderBottom(1).BorderColor("#E2E8F0").Padding(6);

                                    table.Cell().Element(CellStyle).Text((i + 1).ToString());
                                    table.Cell().Element(CellStyle).Text(ticket.SeatCode).Bold();
                                    table.Cell().Element(CellStyle).Text(ticket.SeatType);
                                    table.Cell().Element(CellStyle).Text(ticket.TicketStatus);
                                    table.Cell().Element(CellStyle).AlignRight().Text(FormatMoney(ticket.Price));
                                }
                            });
                        });

                        // Row 3: Tổng tiền
                        col.Item().AlignRight().Width(240).Border(1).BorderColor("#CBD5E1").Padding(10).Column(c =>
                        {
                            c.Spacing(4);
                            c.Item().Row(r =>
                            {
                                r.RelativeItem().Text("Tạm tính:");
                                r.ConstantItem(110).AlignRight().Text(FormatMoney(data.SubTotal));
                            });
                            c.Item().Row(r =>
                            {
                                r.RelativeItem().Text("Thuế VAT:");
                                r.ConstantItem(110).AlignRight().Text(FormatMoney(data.TaxAmount));
                            });
                            c.Item().LineHorizontal(1).LineColor("#94A3B8");
                            c.Item().Row(r =>
                            {
                                r.RelativeItem().Text("TỔNG THANH TOÁN:").Bold().FontSize(11);
                                r.ConstantItem(110).AlignRight().Text(FormatMoney(data.TotalAmount)).Bold().FontSize(11).FontColor("#B91C1C");
                            });
                        });

                        // Row 4: Mã QR Check-in
                        col.Item().Border(1).BorderColor("#1B263B").Background("#F8FAFC").Padding(12).Column(c =>
                        {
                            c.Spacing(5);
                            c.Item().Text("MÃ QR CHECK-IN TẠI RẠP").FontSize(10.5f).Bold().FontColor("#1B263B");
                            c.Item().Text("Vui lòng xuất trình mã QR bên dưới cho nhân viên tại quầy soát vé trước giờ chiếu.").FontSize(9).FontColor("#475569");
                            c.Item().LineHorizontal(1).LineColor("#CBD5E1");

                            foreach (var ticket in data.Tickets)
                            {
                                var qrText = string.IsNullOrWhiteSpace(ticket.QrCode)
                                    ? "(Chưa sinh mã QR - Đơn chưa hoàn tất thanh toán)"
                                    : ticket.QrCode;

                                c.Item().PaddingTop(3).Column(tCol =>
                                {
                                    tCol.Item().Text($"Ghế {ticket.SeatCode}  |  Mã vé: {ticket.TicketId}").FontSize(9.5f).Bold();
                                    tCol.Item().Text($"QR: {qrText}").FontSize(8.5f).FontColor("#0F172A");
                                });
                            }
                        });
                    });

                    // Footer
                    page.Footer().BorderTop(1).BorderColor("#E2E8F0").PaddingTop(6).Row(row =>
                    {
                        row.RelativeItem().Text("Cảm ơn quý khách đã chọn Cinema Booking! Chúc quý khách xem phim vui vẻ.").FontSize(8.5f).FontColor("#64748B");
                        row.ConstantItem(90).AlignRight().Text(text =>
                        {
                            text.DefaultTextStyle(s => s.FontSize(8.5f).FontColor("#64748B"));
                            text.Span("Trang ");
                            text.CurrentPageNumber();
                            text.Span(" / ");
                            text.TotalPages();
                        });
                    });
                });
            });

            return document.GeneratePdf();
        }
    }
}