using System.ComponentModel.DataAnnotations;

namespace NineCafeWebApi.DTOs.Products
{
    public class CreateProductDto
    {
        [Required(ErrorMessage = "SKU is required.")]
        [StringLength(50)]
        public string Sku { get; set; } = string.Empty;

        [Required(ErrorMessage = "Product name is required.")]
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [StringLength(80)]
        public string Category { get; set; } = "General";

        [Range(0, 1000000, ErrorMessage = "Price must be non-negative.")]
        public decimal Price { get; set; }

        [Range(0, 1000000, ErrorMessage = "Stock must be non-negative.")]
        public int Stock { get; set; }

        [RegularExpression("^(active|inactive)$", ErrorMessage = "Status must be 'active' or 'inactive'.")]
        public string Status { get; set; } = "active";
    }
}
