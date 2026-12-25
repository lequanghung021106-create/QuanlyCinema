using System;

namespace Cinema.DTOs
{
    public class SuatChieuDto
    {
        public int Id { get; set; }
        public int MovieId { get; set; }
        public string? MovieTitle { get; set; }
        public int AuditoriumId { get; set; }
        public string? AuditoriumName { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public decimal BasePrice { get; set; }
        public string Status { get; set; } = "Scheduled";
    }

    public class SoDoGheDto
    {
        public int SeatId { get; set; }
        public string SeatCode { get; set; } = string.Empty;
        public string SeatType { get; set; } = "Standard";
        public decimal FinalPrice { get; set; }
        public string BookingStatus { get; set; } = "Available";
    }

    public class SuatChieuTaoMoiRequest
    {
        public int MovieId { get; set; }
        public int AuditoriumId { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public decimal BasePrice { get; set; }
    }

    public class SuatChieuCapNhatRequest : SuatChieuTaoMoiRequest
    {
        public int Id { get; set; }
        public string Status { get; set; } = "Scheduled";
    }
}