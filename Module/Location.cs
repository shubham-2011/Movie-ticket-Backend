using System.ComponentModel.DataAnnotations;

namespace dotnet_movie_api.Module
{
    public class Location
    {
        public int Id { get; set; }
        public string? State { get; set; }
        public string? city { get; set; }
        public string? location { get; set; }
        public double? Lat { get; set; }
        public double? Lng { get; set; }

        [MaxLength(2)]
        public string CountryCode { get; set; } = "IN";
    }
}
