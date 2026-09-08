using Microsoft.AspNetCore.Http;

namespace foglalas.Services;

public class PhotoStorage
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

    private readonly IWebHostEnvironment _environment;
    private readonly IConfiguration _config;

    public PhotoStorage(IWebHostEnvironment environment, IConfiguration config)
    {
        _environment = environment;
        _config = config;
    }

    public async Task<List<string>> SaveAsync(IEnumerable<IFormFile> files, string relativeFolder)
    {
        var result = new List<string>();
        var url = "/" + relativeFolder.Trim('/').Replace('\\', '/');
        var folder = ResolvePhysicalFolder(url);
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
            result.Add(url + "/" + name);
        }

        return result;
    }

    /// <summary>
    /// A "/uploads/..." URL-hez tartozó fizikai mappa. A partnerek feltöltött képei a publikus
    /// (foglalas) projekttel KÖZÖS mappába kerülnek (Uploads:RootPath), mert a szállások a
    /// publikus oldalon jelennek meg — ha csak a saját (admin) wwwroot-unkba mentenénk, ott
    /// 404-et adna a kép. Lásd EditorController.UploadImage, ugyanez a minta.
    /// </summary>
    private string ResolvePhysicalFolder(string url)
    {
        var relative = url.TrimStart('/');
        var uploadsRoot = _config["Uploads:RootPath"];

        if (!string.IsNullOrWhiteSpace(uploadsRoot) &&
            relative.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase))
        {
            // A közös mappa MAGA az "/uploads" gyökér (lásd Program.cs static file provider),
            // ezért az URL első szegmensét le kell vágni a fizikai útvonalról.
            var inside = relative["uploads/".Length..].Replace('/', Path.DirectorySeparatorChar);
            return Path.Combine(uploadsRoot, inside);
        }

        return Path.Combine(_environment.WebRootPath, relative.Replace('/', Path.DirectorySeparatorChar));
    }
}
