using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace dotnet_movie_api.Module
{
    [Table("Theaters")]
    public class Theater
    {
        public int Id { get; set; }
        public int? LocationId { get; set; }
        public string Name { get; set; } = string.Empty;
        public double? Lat { get; set; }
        public double? Lng { get; set; }

        [MaxLength(500)]
        public string? FormattedAddress { get; set; }

        [MaxLength(120)]
        public string? Locality { get; set; }

        [MaxLength(15)]
        public string? PostalCode { get; set; }

        [MaxLength(255)]
        public string? GooglePlaceId { get; set; }

        [ForeignKey("LocationId")]
        public Location? Location { get; set; } 
       
        public List<Screen> Screens { get; set; } = new();
    }
}
