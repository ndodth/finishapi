using PCF.API.Exceptions;

namespace PCF.API.Utils;

public static class UploadUtils
{
    private static IConfiguration Configuration { get; set; } = null!;

    public static void Init(IConfiguration configuration)
    {
        Configuration = configuration;
    }
    /// <summary>
    /// Upload file และคืนค่าเป็น relative path เช่น: uploads/products/xxx.png
    /// </summary>
    public static async Task<string> UploadFileAsync(IFormFile file, string uploadFolder)
    {
        if (file == null || file.Length == 0)
            throw new ArgumentException("No file uploaded.");

        uploadFolder = uploadFolder.Trim('/');
        uploadFolder = Path.Combine("uploads", uploadFolder);

        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";

        var root = Directory.GetCurrentDirectory();
        var wwwroot = Path.Combine(root, "wwwroot");
        var targetFolder = Path.Combine(wwwroot, uploadFolder);

        if (!Directory.Exists(targetFolder))
            Directory.CreateDirectory(targetFolder);

        var fullPath = Path.Combine(targetFolder, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        // ✅ เก็บแค่ relative path
        return $"{uploadFolder}/{fileName}";
    }

    /// <summary>
    /// ลบไฟล์จาก relative path หรือ URL
    /// </summary>
    public static void DeleteFile(string? pathOrUrl)
    {
        if (string.IsNullOrWhiteSpace(pathOrUrl)) return;

        try
        {
            var root = Directory.GetCurrentDirectory();
            var wwwroot = Path.Combine(root, "wwwroot/uploads");

            string relativePath;

            // https://domain/uploads/a.png → uploads/a.png
            relativePath = Uri.TryCreate(pathOrUrl, UriKind.Absolute, out var uri) ? uri.AbsolutePath.TrimStart('/') :
                // /uploads/a.png หรือ uploads/a.png
                pathOrUrl.TrimStart('/');

            var fullPath = Path.Combine(
                wwwroot,
                relativePath.Replace("/", Path.DirectorySeparatorChar.ToString())
            );

            if (!fullPath.StartsWith(wwwroot)) return;

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
        catch
        {
            // ignored
        }
    }
    
    public static string? ToImageUrl(string? path)
    {
            if (string.IsNullOrEmpty(path))
                return null;

            var domain = Configuration["Url:Domain"];
            if (domain == null)
            {
                throw new InternalServerErrorException("can't get Domain name");
            }
            return $"{domain.TrimEnd('/')}/{path.TrimStart('/')}";
    }
    

}