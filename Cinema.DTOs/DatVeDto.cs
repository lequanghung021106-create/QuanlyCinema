using System;
using System.Collections.Generic;

namespace Cinema.DTOs
{
    public class GiuGheRequest
    {
        public int UserId { get; set; }
        public int ShowtimeId { get; set; }
        public List<int> SeatIds { get; set; } = new();
    }

    public class KetQuaGiuGhe
    {
        public bool ThanhCong { get; set; }
        public string ThongBao { get; set; } = string.Empty;
        public Guid? ReservationId { get; set; }
    }

    public class HoanVeRequest
    {
        public Guid TicketId { get; set; }
        public int UserId { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class DoiGheRequest
    {
        public Guid TicketId { get; set; }
        public int NewSeatId { get; set; }
    }
}