// e.g., src/SchoolManagementSystem.Shared/Options/JwtOptions.cs
namespace SchoolManagementSystem.Shared.Options
{
    public sealed class JwtOptions
    {
        public string Key { get; set; } = string.Empty;       // plain text or Base64
        public string Issuer { get; set; } = string.Empty;
        public string Audience { get; set; } = string.Empty;
        public int DurationInMinutes { get; set; } = 60;
        // Optional future fields: Algorithm, KeyId (kid), etc.
    }
}
