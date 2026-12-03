using eShopModernized.Models;
using Microsoft.EntityFrameworkCore;

namespace eShopModernized.Data;

/// <summary>
/// Seeds the legacy preconfigured catalog (FR-001). Source of truth:
/// legacy/src/eShopLegacyMVC/Models/Infrastructure/PreconfiguredData.cs (spec.yaml L7815),
/// used by the legacy app because UseCustomizationData=false.
/// </summary>
public static class CatalogSeedData
{
    public static async Task InitializeAsync(CatalogContext context)
    {
        if (await context.CatalogBrands.AnyAsync())
        {
            return;
        }

        await context.CatalogBrands.AddRangeAsync(Brands());
        await context.CatalogTypes.AddRangeAsync(Types());
        await context.CatalogItems.AddRangeAsync(Items());
        await context.SaveChangesAsync();
    }

    public static IEnumerable<CatalogBrand> Brands() =>
    [
        new() { Id = 1, Brand = "Azure" },
        new() { Id = 2, Brand = ".NET" },
        new() { Id = 3, Brand = "Visual Studio" },
        new() { Id = 4, Brand = "SQL Server" },
        new() { Id = 5, Brand = "Other" },
    ];

    public static IEnumerable<CatalogType> Types() =>
    [
        new() { Id = 1, Type = "Mug" },
        new() { Id = 2, Type = "T-Shirt" },
        new() { Id = 3, Type = "Sheet" },
        new() { Id = 4, Type = "USB Memory Stick" },
    ];

    public static IEnumerable<CatalogItem> Items() =>
    [
        Item(1, 2, 2, ".NET Bot Black Hoodie", 19.5m),
        Item(2, 1, 2, ".NET Black & White Mug", 8.50m),
        Item(3, 2, 5, "Prism White T-Shirt", 12m),
        Item(4, 2, 2, ".NET Foundation T-shirt", 12m),
        Item(5, 3, 5, "Roslyn Red Sheet", 8.5m),
        Item(6, 2, 2, ".NET Blue Hoodie", 12m),
        Item(7, 2, 5, "Roslyn Red T-Shirt", 12m),
        Item(8, 2, 5, "Kudu Purple Hoodie", 8.5m),
        Item(9, 1, 5, "Cup<T> White Mug", 12m),
        Item(10, 3, 2, ".NET Foundation Sheet", 12m),
        Item(11, 3, 2, "Cup<T> Sheet", 8.5m),
        Item(12, 2, 5, "Prism White TShirt", 12m),
    ];

    private static CatalogItem Item(int id, int typeId, int brandId, string name, decimal price) => new()
    {
        Id = id,
        CatalogTypeId = typeId,
        CatalogBrandId = brandId,
        AvailableStock = 100,
        Description = name,
        Name = name,
        Price = price,
        PictureFileName = $"{id}.png",
    };
}
