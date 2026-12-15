using System.ComponentModel.DataAnnotations;

namespace dotnet_movie_api.Contracts;

/// <summary>Request for adding a city and state to the location catalog.</summary>
public sealed record CreateLocationRequest
{
    [Required, StringLength(100)]
    public required string City { get; init; }

    [Required, StringLength(100)]
    public required string State { get; init; }

    [Required, StringLength(2, MinimumLength = 2), RegularExpression("^[A-Za-z]{2}$")]
    public string CountryCode { get; init; } = "IN";
}

/// <summary>Request for updating a city and state in the location catalog.</summary>
public sealed record UpdateLocationRequest
{
    [Required, StringLength(100)]
    public required string City { get; init; }

    [Required, StringLength(100)]
    public required string State { get; init; }

    [Required, StringLength(2, MinimumLength = 2), RegularExpression("^[A-Za-z]{2}$")]
    public string CountryCode { get; init; } = "IN";
}

/// <summary>A city in the location catalog.</summary>
public sealed record LocationResponse(
    int Id,
    string City,
    string State,
    string CountryCode,
    string? Location,
    double? Lat,
    double? Lng);

/// <summary>Request for creating a theater inside an existing city.</summary>
public sealed record CreateTheaterRequest
{
    [Required, StringLength(150)]
    public required string Name { get; init; }

    [Range(1, int.MaxValue)]
    public int LocationId { get; init; }

    [Required, StringLength(500)]
    public required string FormattedAddress { get; init; }

    [StringLength(120)]
    public string? Locality { get; init; }

    [StringLength(15)]
    public string? PostalCode { get; init; }

    [StringLength(255)]
    public string? GooglePlaceId { get; init; }

    [Range(-90, 90)]
    public double? Lat { get; init; }

    [Range(-180, 180)]
    public double? Lng { get; init; }
}

/// <summary>Request for updating a theater and its venue details.</summary>
public sealed record UpdateTheaterRequest
{
    [Required, StringLength(150)]
    public required string Name { get; init; }

    [Range(1, int.MaxValue)]
    public int LocationId { get; init; }

    [Required, StringLength(500)]
    public required string FormattedAddress { get; init; }

    [StringLength(120)]
    public string? Locality { get; init; }

    [StringLength(15)]
    public string? PostalCode { get; init; }

    [StringLength(255)]
    public string? GooglePlaceId { get; init; }

    [Range(-90, 90)]
    public double? Lat { get; init; }

    [Range(-180, 180)]
    public double? Lng { get; init; }
}

/// <summary>A theater and its city and venue details.</summary>
public sealed record TheaterResponse(
    int Id,
    string Name,
    int? LocationId,
    LocationResponse? Location,
    string? FormattedAddress,
    string? Locality,
    string? PostalCode,
    string? GooglePlaceId,
    double? Lat,
    double? Lng);

/// <summary>Request for creating a screen in a theater.</summary>
public sealed record CreateScreenRequest
{
    [Required, StringLength(100)]
    public required string Name { get; init; }

    [Range(1, int.MaxValue)]
    public int Capacity { get; init; }

    [Required, StringLength(40)]
    public string ScreenType { get; init; } = "2D";

    [Range(1, int.MaxValue)]
    public int TheaterId { get; init; }
}

/// <summary>Request for updating a theater screen.</summary>
public sealed record UpdateScreenRequest
{
    [Required, StringLength(100)]
    public required string Name { get; init; }

    [Range(1, int.MaxValue)]
    public int Capacity { get; init; }

    [Required, StringLength(40)]
    public string ScreenType { get; init; } = "2D";

    [Range(1, int.MaxValue)]
    public int TheaterId { get; init; }
}

/// <summary>A screen with its theater and city names.</summary>
public sealed record ScreenResponse(
    int Id,
    string Name,
    int Capacity,
    string ScreenType,
    string LayoutStyle,
    int TheaterId,
    string TheaterName,
    int? LocationId,
    string? City,
    string? State);

/// <summary>A screen and its configured seats for a booking flow.</summary>
public sealed record ScreenDetailsResponse(
    int Id,
    string Name,
    int Capacity,
    string ScreenType,
    string LayoutStyle,
    int TheaterId,
    string TheaterName,
    int? LocationId,
    string? City,
    string? State,
    IReadOnlyList<ScreenSeatResponse> Seats);

/// <summary>A seat configured on a screen.</summary>
public sealed record ScreenSeatResponse(
    int Id,
    string Row,
    int Number,
    string SeatType,
    decimal Price,
    int ScreenId);
