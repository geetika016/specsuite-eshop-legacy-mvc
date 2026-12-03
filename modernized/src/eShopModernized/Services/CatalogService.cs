using eShopModernized.Data;
using eShopModernized.Models;
using eShopModernized.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace eShopModernized.Services;

public class CatalogService(CatalogContext db, CatalogItemIdGenerator indexGenerator) : ICatalogService
{
    public CatalogItem? FindCatalogItem(int id)
    {
        return db.CatalogItems.Include(c => c.CatalogBrand).Include(c => c.CatalogType).FirstOrDefault(ci => ci.Id == id);
    }

    public IEnumerable<CatalogBrand> GetCatalogBrands()
    {
        return db.CatalogBrands.OrderBy(b => b.Id).ToList();
    }

    public IEnumerable<CatalogType> GetCatalogTypes()
    {
        return db.CatalogTypes.OrderBy(t => t.Id).ToList();
    }

    public PaginatedItemsViewModel<CatalogItem> GetCatalogItemsPaginated(int pageSize, int pageIndex)
    {
        var totalItems = db.CatalogItems.LongCount();
        var itemsOnPage = db.CatalogItems
            .Include(c => c.CatalogBrand)
            .Include(c => c.CatalogType)
            .OrderBy(c => c.Id)
            .Skip(pageSize * pageIndex)
            .Take(pageSize)
            .ToList();

        return new PaginatedItemsViewModel<CatalogItem>(pageIndex, pageSize, totalItems, itemsOnPage);
    }

    public async Task CreateCatalogItemAsync(CatalogItem catalogItem)
    {
        catalogItem.Id = indexGenerator.GetNextSequenceValue(db);
        db.CatalogItems.Add(catalogItem);
        await db.SaveChangesAsync();
    }

    public async Task UpdateCatalogItemAsync(CatalogItem catalogItem)
    {
        db.Entry(catalogItem).State = EntityState.Modified;
        await db.SaveChangesAsync();
    }

    public async Task RemoveCatalogItemAsync(CatalogItem catalogItem)
    {
        db.CatalogItems.Remove(catalogItem);
        await db.SaveChangesAsync();
    }

    public bool IsBrandInUse(int brandId) => db.CatalogItems.Any(i => i.CatalogBrandId == brandId);

    public async Task RemoveCatalogBrandAsync(CatalogBrand brand)
    {
        db.CatalogBrands.Remove(brand);
        await db.SaveChangesAsync();
    }
}
