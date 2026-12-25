namespace Cinema.DTOs
{
    public class PhongChieuDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int TotalSeats { get; set; }
        public string Status { get; set; } = "Active";
    }

    public class PhongChieuTaoMoiRequest
    {
        public string Name { get; set; } = string.Empty;
        public int TotalSeats { get; set; }
        public string Status { get; set; } = "Active";
    }

    public class PhongChieuCapNhatRequest : PhongChieuTaoMoiRequest
    {
        public int Id { get; set; }
    }
}