using System;

namespace Cinema.DTOs
{
    public class BaoCaoDoanhThuDto
    {
        public int MovieId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int TotalTicketsSold { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    public class BaoCaoSuatChieuDto
    {
        public int ShowtimeId { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public string Auditorium { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public decimal BasePrice { get; set; }
        public int TotalTicketsSold { get; set; }
        public decimal TotalRevenue { get; set; }
        public int Capacity { get; set; }
    }
}