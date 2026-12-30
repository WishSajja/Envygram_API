namespace Envygram_API.DTOs
{
    public class UpdatePostRequest
    {
        public string? Description { get; set; }

        public IFormFile? Image { get; set; }

        public bool RemoveImage { get; set; } = false;
    }
}
