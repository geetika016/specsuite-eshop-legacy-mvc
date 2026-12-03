using eShopModernized.Services;
using Microsoft.AspNetCore.Mvc;

namespace eShopModernized.Controllers;

/// <summary>Legacy Web API contract api/{controller}/{id} (FR-003; spec.yaml L1189).</summary>
[ApiController]
[Route("api/[controller]")]
public class BrandsController(ICatalogService service) : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(service.GetCatalogBrands());

    [HttpGet("{id:int}")]
    public IActionResult Get(int id)
    {
        var brand = service.GetCatalogBrands().FirstOrDefault(x => x.Id == id);
        return brand == null ? NotFound() : Ok(brand);
    }

    /// <summary>
    /// Approved deviation D-1 (specs/001-legacy-parity): legacy returned 200 without deleting.
    /// Now: 404 unknown, 409 while catalog items reference the brand, 200 after deleting an unused brand.
    /// </summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var brand = service.GetCatalogBrands().FirstOrDefault(x => x.Id == id);
        if (brand == null)
        {
            return NotFound();
        }

        if (service.IsBrandInUse(id))
        {
            return Conflict(new { message = $"Brand {id} is used by catalog items and cannot be deleted." });
        }

        await service.RemoveCatalogBrandAsync(brand);
        return Ok();
    }
}
