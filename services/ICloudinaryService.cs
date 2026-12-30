using Envygram_API.models;

namespace Envygram_API.services
{
    public interface ICloudinaryService
    {
        Task<CloudinaryUploadResult> UploadImageAsync(
            IFormFile file, string folder);

        Task<bool> DeleteImageAsync(string publicId);
    }
}
