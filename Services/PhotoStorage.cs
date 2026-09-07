using Microsoft.AspNetCore.Http;

namespace foglalas.Services;

public class PhotoStorage
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

    private readonly IWebHostEnvironment _environment;

    public PhotoStorage(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<List<string>> SaveAsync(IEnumerable<IFormFile> files, string relativeFolder)
    {
        var result = new List<string>();
        var folder = Path.Combine(_environment.WebRootPath, relativeFolder.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(folder);

        foreach (var file in files.Where(f => f.Length > 0))
        {
            var extension = Path.GetExtension(file.FileName);
            if (!AllowedExtensions.Contains(extension) || file.Length > 15 * 1024 * 1024)
                continue;

            var name = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
            var fullPath = Path.Combine(folder, name);
            await using var stream = File.Create(fullPath);
            await file.CopyToAsync(stream);
            result.Add("/" + relativeFolder.Trim('/').Replace('\\', '/') + "/" + name);
        }

        return result;
    }
}
