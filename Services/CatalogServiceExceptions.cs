namespace dotnet_movie_api.Services;

public sealed class CatalogConflictException : Exception
{
    public CatalogConflictException(string message) : base(message) { }
}

public sealed class CatalogValidationException : Exception
{
    public CatalogValidationException(string message) : base(message) { }
}

public enum CatalogDeleteStatus
{
    Deleted,
    NotFound,
    InUse
}
