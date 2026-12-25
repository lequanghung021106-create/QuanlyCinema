using System;

namespace Cinema.DTOs
{
    public class TimKiemPhimRequest
    {
        public string? Keyword { get; set; }
        public string? Genre { get; set; }
        public string? Rating { get; set; }
        public string? SortBy { get; set; } = "Title";
        public string? SortDir { get; set; } = "ASC";
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    public class PhimDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Genre { get; set; } = string.Empty;
        public int Duration { get; set; }
        public string Rating { get; set; } = string.Empty;
        public string? Language { get; set; }
        public DateTime? ReleaseDate { get; set; }
        public string? PosterUrl { get; set; }
        public string Status { get; set; } = "Showing";
        public int TotalRows { get; set; }
    }

    public class PhimTaoMoiRequest
    {
        public string Title { get; set; } = string.Empty;
        public string Genre { get; set; } = string.Empty;
        public int Duration { get; set; }
        public string Rating { get; set; } = "P";
        public string Language { get; set; } = "Vietsub";
        public DateTime? ReleaseDate { get; set; }
        public string PosterUrl { get; set; } = string.Empty;
        public string Status { get; set; } = "Showing";
    }

    public class PhimCapNhatRequest : PhimTaoMoiRequest
    {
        public int Id { get; set; }
    }
}