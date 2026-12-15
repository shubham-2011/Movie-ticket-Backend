namespace dotnet_movie_api.Module
{
    public sealed class UserRegistrationRequest
    {
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? Password { get; set; }
    }
}
