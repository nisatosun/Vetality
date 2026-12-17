namespace Vetality.Web.Services;

// Photo files of pets (F8, D64) and veterinarians (F3, D119): one place for the type, size and name rules (D4).
// Only files here; which record a photo belongs to, and who may see it, is decided by the calling service.
public class PhotoStorage(IWebHostEnvironment environment)
{
    private const long MaxPhotoBytes = 2 * 1024 * 1024;   // 2 MB (D64)

    // Outside wwwroot, so a photo is only reachable through a controller action that checks who asks (D64, S8).
    private string PhotoFolder => Path.Combine(environment.ContentRootPath, "App_Data", "uploads");

    // Checks and writes the file; returns the new file name to store in the record.
    public async Task<ServiceResult<string>> SaveAsync(IFormFile? photo)
    {
        if (photo is null || photo.Length == 0)
            return ServiceResult<string>.Failure(ServiceErrorType.Validation, "Bir fotoğraf dosyası seçin.");
        if (photo.Length > MaxPhotoBytes)
            return ServiceResult<string>.Failure(ServiceErrorType.Validation, "Fotoğraf en fazla 2 MB olabilir.");

        // The user's file name and Content-Type are never used: both can be anything.
        var extension = await DetectImageExtensionAsync(photo);
        if (extension is null)
            return ServiceResult<string>.Failure(ServiceErrorType.Validation, "Yalnızca JPEG veya PNG fotoğraf yüklenebilir.");

        // Random name (D9): no user text reaches the path, and names cannot be guessed.
        var fileName = Guid.NewGuid().ToString("N") + extension;
        Directory.CreateDirectory(PhotoFolder);   // does nothing if it already exists
        await using (var file = new FileStream(Path.Combine(PhotoFolder, fileName), FileMode.CreateNew))
        {
            await photo.CopyToAsync(file);   // opens a new read stream, from the first byte
        }
        return ServiceResult<string>.Success(fileName);
    }

    // File name → full path + MIME type; null when there is no photo or the file is missing on disk.
    public PetPhoto? Find(string? fileName)
    {
        if (fileName is null)
            return null;

        var path = Path.Combine(PhotoFolder, fileName);
        if (!File.Exists(path))
            return null;

        // The extension was decided from the file's own bytes when it was saved.
        return new PetPhoto(path, fileName.EndsWith(".png") ? "image/png" : "image/jpeg");
    }

    // A file that cannot be deleted does not make the operation fail (D64): at worst an unused file remains.
    public void TryDelete(string? fileName)
    {
        if (fileName is null)
            return;
        try
        {
            File.Delete(Path.Combine(PhotoFolder, fileName));   // no error if it does not exist
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    // Reads the "magic number" at the start of the file: the real type, whatever its name says.
    // JPEG: FF D8 FF · PNG: 89 50 4E 47 0D 0A 1A 0A. Anything else → null.
    private static async Task<string?> DetectImageExtensionAsync(IFormFile photo)
    {
        var header = new byte[8];
        await using var stream = photo.OpenReadStream();
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);

        if (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return ".jpg";
        if (read == 8 && header.SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return ".png";
        return null;
    }
}
