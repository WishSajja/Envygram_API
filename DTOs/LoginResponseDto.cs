namespace Envygram_API.DTOs
{
    public class LoginResponseDto
    {
        public string AccessToken { get; set; } = string.Empty;

        public string RefreshToken { get; set; } = string.Empty;

        public int Expiresin { get; set; }

        public UserProfileDto User { get; set; } = null!;
    }
}
