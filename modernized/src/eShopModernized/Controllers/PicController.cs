using eShopModernized.Services;
using Microsoft.AspNetCore.Mvc;

namespace eShopModernized.Controllers;

/// <summary>Serves catalog pictures from wwwroot/Pics through one code path for every item (FR-002).</summary>
public class PicController(ICatalogService service, IWebHostEnvironment env) : Controller
{
    public const string GetPicRouteName = "GetPic";

    [HttpGet("items/{catalogItemId:int}/pic", Name = GetPicRouteName)]
    public IActionResult Index(int catalogItemId)
    {
        if (catalogItemId <= 0)
        {
            return BadRequest();
        }

        var item = service.FindCatalogItem(catalogItemId);
        if (item == null)
        {
            return NotFound();
        }

        // PictureFileName is user-editable, so it may only name a file directly inside Pics/ (no traversal).
        var picsRoot = Path.GetFullPath(Path.Combine(env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot"), "Pics"));
        var fileName = Path.GetFileName(item.PictureFileName ?? string.Empty);
        var path = Path.GetFullPath(Path.Combine(picsRoot, fileName));
        if (string.IsNullOrEmpty(fileName)
            || !path.StartsWith(picsRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            || !System.IO.File.Exists(path))
        {
            return NotFound();
        }

        return PhysicalFile(path, GetImageMimeTypeFromImageFileExtension(Path.GetExtension(fileName)));
    }

    private static string GetImageMimeTypeFromImageFileExtension(string? extension)
    {
        return extension?.ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".bmp" => "image/bmp",
            ".tiff" => "image/tiff",
            ".wmf" => "image/wmf",
            ".jp2" => "image/jp2",
            ".svg" => "image/svg+xml",
            _ => "application/octet-stream"
        };
    }
}
