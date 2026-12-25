using Microsoft.EntityFrameworkCore;
using NineCafeWebApi.Data;
using NineCafeWebApi.DTOs.Products;
using NineCafeWebApi.Models;

namespace NineCafeWebApi.Services.Products
{
    public class ProductService : IProductService
    {
        private readonly AppDbContext _context;

        public ProductService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<ProductResponseDto>> GetAllProductsAsync(string? search = null, string? status = null)
        {
            var query = _context.Products.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(p =>
                    p.Sku.ToLower().Contains(term) ||
                    p.Name.ToLower().Contains(term) ||
                    p.Category.ToLower().Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                var normalizedStatus = status.Trim().ToLower();
                query = query.Where(p => p.Status.ToLower() == normalizedStatus);
            }

            return await query
                .OrderBy(p => p.Sku)
                .Select(p => ToDto(p))
                .ToListAsync();
        }

        public async Task<ProductResponseDto?> GetProductByIdAsync(int id)
        {
            var product = await _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
            return product == null ? null : ToDto(product);
        }

        public async Task<(ProductResponseDto? Product, string? Error, bool IsConflict)> CreateProductAsync(CreateProductDto dto)
        {
            var normalizedSku = dto.Sku.Trim().ToUpperInvariant();
            bool skuExists = await _context.Products.AnyAsync(p => p.Sku == normalizedSku);
            if (skuExists)
            {
                return (null, $"Product with SKU '{normalizedSku}' already exists.", true);
            }

            var product = new Product
            {
                Sku = normalizedSku,
                Name = dto.Name.Trim(),
                Category = string.IsNullOrWhiteSpace(dto.Category) ? "General" : dto.Category.Trim(),
                Price = dto.Price,
                Stock = dto.Stock,
                Status = dto.Status.Trim().ToLowerInvariant(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return (ToDto(product), null, false);
        }

        public async Task<(ProductResponseDto? Product, string? Error, bool IsNotFound, bool IsConflict)> UpdateProductAsync(int id, CreateProductDto dto)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return (null, $"Product with ID {id} was not found.", true, false);
            }

            var normalizedSku = dto.Sku.Trim().ToUpperInvariant();
            if (!string.Equals(product.Sku, normalizedSku, StringComparison.OrdinalIgnoreCase))
            {
                bool isReferenced = await _context.RecommendationRules
                    .AnyAsync(r => r.TriggerSku == product.Sku || r.TargetSku == product.Sku);
                if (isReferenced)
                {
                    return (null, $"Cannot change SKU '{product.Sku}' because it is referenced by existing recommendation rules.", false, true);
                }

                bool skuExists = await _context.Products.AnyAsync(p => p.Sku == normalizedSku && p.Id != id);
                if (skuExists)
                {
                    return (null, $"Product with SKU '{normalizedSku}' already exists.", false, true);
                }
            }

            product.Sku = normalizedSku;
            product.Name = dto.Name.Trim();
            product.Category = string.IsNullOrWhiteSpace(dto.Category) ? "General" : dto.Category.Trim();
            product.Price = dto.Price;
            product.Stock = dto.Stock;
            product.Status = dto.Status.Trim().ToLowerInvariant();
            product.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return (ToDto(product), null, false, false);
        }

        public async Task<(bool Success, string? Error, bool IsNotFound, bool IsConflict)> DeleteProductAsync(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return (false, $"Product with ID {id} was not found.", true, false);
            }

            bool isReferenced = await _context.RecommendationRules
                .AnyAsync(r => r.TriggerSku == product.Sku || r.TargetSku == product.Sku);
            if (isReferenced)
            {
                return (false, $"Cannot delete product '{product.Sku}' because it is referenced by one or more recommendation rules.", false, true);
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            return (true, null, false, false);
        }

        private static ProductResponseDto ToDto(Product p) => new()
        {
            Id = p.Id,
            Sku = p.Sku,
            Name = p.Name,
            Category = p.Category,
            Price = p.Price,
            Stock = p.Stock,
            Status = p.Status,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        };
    }
}
