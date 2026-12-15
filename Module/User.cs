using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace dotnet_movie_api.Module
{
    public class User
    {

        public int Id { get; set; }

        public string? Name { get; set; }

        [EmailAddress]
        [MaxLength(320)]
        public string? Email { get; set; }

        [JsonIgnore]
        public string? Password { get; set; }
        public string Role { get; set; } = "user";

        // Relationship
        public List<Booking>? Bookings { get; set; }
    }
}
