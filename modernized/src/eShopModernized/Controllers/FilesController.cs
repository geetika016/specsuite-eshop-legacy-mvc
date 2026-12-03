using eShopModernized.Infrastructure;
using eShopModernized.Models;
using eShopModernized.Services;
using Microsoft.AspNetCore.Mvc;

namespace eShopModernized.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FilesController(ICatalogService service) : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        var brands = service.GetCatalogBrands()
            .Select(b => new BrandExportDto
            {
                Id = b.Id,
                Brand = b.Brand
            })
            .ToList();

        var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(brands.Count);
            foreach (var brand in brands)
            {
                writer.Write(brand.Id);
                writer.Write(brand.Brand);
            }
        }

        stream.Seek(0, SeekOrigin.Begin);
        return File(stream, "application/octet-stream");
    }
}
