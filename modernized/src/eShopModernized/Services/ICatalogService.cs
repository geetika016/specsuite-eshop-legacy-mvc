using eShopModernized.Models;
using eShopModernized.ViewModels;

namespace eShopModernized.Services;

public interface ICatalogService
{
    CatalogItem? FindCatalogItem(int id);
    IEnumerable<CatalogBrand> GetCatalogBrands();
    IEnumerable<CatalogType> GetCatalogTypes();
    PaginatedItemsViewModel<CatalogItem> GetCatalogItemsPaginated(int pageSize, int pageIndex);
    Task CreateCatalogItemAsync(CatalogItem catalogItem);
    Task UpdateCatalogItemAsync(CatalogItem catalogItem);
    Task RemoveCatalogItemAsync(CatalogItem catalogItem);
    bool IsBrandInUse(int brandId);
    Task RemoveCatalogBrandAsync(CatalogBrand brand);
}
