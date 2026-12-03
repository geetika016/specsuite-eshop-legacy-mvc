using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace eShopModernized.Models;

public class CatalogItem
{
    public const string DefaultPictureName = "dummy.png";

    public CatalogItem()
    {
        PictureFileName = DefaultPictureName;
    }

    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    // Legacy validation (FR-008): legacy/src/eShopLegacyMVC/Models/CatalogItem.cs
    [RegularExpression(@"^\d+(\.\d{0,2})*$", ErrorMessage = "The field Price must be a positive number with maximum two decimals.")]
    [Range(0, 1000000)]
    [DataType(DataType.Currency)]
    public decimal Price { get; set; }

    [Required]
    public string PictureFileName { get; set; } = DefaultPictureName;

    [NotMapped]
    [ValidateNever]
    public string PictureUri { get; set; } = string.Empty;

    public int CatalogTypeId { get; set; }
    // Navigation properties are loaded by EF, never posted. Without [ValidateNever], <Nullable>enable</Nullable>
    // makes them implicitly required and every valid create/edit post fails silently (probe 'create').
    [ValidateNever]
    public CatalogType CatalogType { get; set; } = null!;

    public int CatalogBrandId { get; set; }
    [ValidateNever]
    public CatalogBrand CatalogBrand { get; set; } = null!;

    [Range(0, 10000000, ErrorMessage = "The field Stock must be between 0 and 10 million.")]
    public int AvailableStock { get; set; }

    [Range(0, 10000000, ErrorMessage = "The field Restock must be between 0 and 10 million.")]
    public int RestockThreshold { get; set; }

    [Range(0, 10000000, ErrorMessage = "The field Max stock must be between 0 and 10 million.")]
    public int MaxStockThreshold { get; set; }
    public bool OnReorder { get; set; }
}
