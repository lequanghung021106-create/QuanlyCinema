using System;
using System.Collections.Generic;

namespace Cinema.DTOs
{
    public class ThanhToanRequest
    {
        public Guid ReservationId { get; set; }
        public string PaymentMethod { get; set; } = "VNPay";
        public string TransactionId { get; set; } = string.Empty;
    }

    public class KiemVeRequest
    {
        public string QrCode { get; set; } = string.Empty;
    }

    public class ThongTinInVeHoaDonDto
    {
        public Guid ReservationId { get; set; }
        public string ReservationCode { get; set; } = string.Empty;
        public Guid? InvoiceId { get; set; }
        public string? InvoiceNo { get; set; }
        public DateTime? InvoiceDate { get; set; }

        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string? CustomerPhone { get; set; }

        public string MovieTitle { get; set; } = string.Empty;
        public string AuditoriumName { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }

        public decimal SubTotal { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }

        public string PaymentMethod { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public string ReservationStatus { get; set; } = string.Empty;

        public List<ChiTietVeInDto> Tickets { get; set; } = new();
    }

    public class ChiTietVeInDto
    {
        public Guid TicketId { get; set; }
        public string SeatCode { get; set; } = string.Empty;
        public string SeatType { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string TicketStatus { get; set; } = string.Empty;
        public string? QrCode { get; set; }
    }
}