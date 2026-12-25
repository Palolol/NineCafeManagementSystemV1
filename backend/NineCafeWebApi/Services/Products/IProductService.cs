using NineCafeWebApi.DTOs.Products;

namespace NineCafeWebApi.Services.Products
{
    public interface IProductService
    {
        Task<IEnumerable<ProductResponseDto>> GetAllProductsAsync(string? search = null, string? status = null);
        Task<ProductResponseDto?> GetProductByIdAsync(int id);
        Task<(ProductResponseDto? Product, string? Error, bool IsConflict)> CreateProductAsync(CreateProductDto dto);
        Task<(ProductResponseDto? Product, string? Error, bool IsNotFound, bool IsConflict)> UpdateProductAsync(int id, CreateProductDto dto);
        Task<(bool Success, string? Error, bool IsNotFound, bool IsConflict)> DeleteProductAsync(int id);
    }
}
