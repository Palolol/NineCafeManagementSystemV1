using Microsoft.AspNetCore.Mvc;
using NineCafeWebApi.Authorization;
using NineCafeWebApi.DTOs.Products;
using NineCafeWebApi.Services.Products;

namespace NineCafeWebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [HasPermission(Perm.PRODUCT_READ)]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _productService;

        public ProductsController(IProductService productService)
        {
            _productService = productService;
        }

        // GET: api/Products?search=&status=
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProductResponseDto>>> GetProducts(
            [FromQuery] string? search = null,
            [FromQuery] string? status = null)
        {
            var products = await _productService.GetAllProductsAsync(search, status);
            return Ok(products);
        }

        // GET: api/Products/5
        [HttpGet("{id}")]
        public async Task<ActionResult<ProductResponseDto>> GetProduct(int id)
        {
            var product = await _productService.GetProductByIdAsync(id);
            if (product == null)
            {
                return NotFound(new { message = $"Product with ID {id} was not found." });
            }
            return Ok(product);
        }

        // POST: api/Products
        [HttpPost]
        [HasPermission(Perm.PRODUCT_CREATE)]
        public async Task<ActionResult<ProductResponseDto>> CreateProduct([FromBody] CreateProductDto dto)
        {
            var (product, error, isConflict) = await _productService.CreateProductAsync(dto);
            if (error != null)
            {
                return isConflict
                    ? Conflict(new { message = error })
                    : BadRequest(new { message = error });
            }

            return CreatedAtAction(nameof(GetProduct), new { id = product!.Id }, product);
        }

        // PUT: api/Products/5
        [HttpPut("{id}")]
        [HasPermission(Perm.PRODUCT_UPDATE)]
        public async Task<ActionResult<ProductResponseDto>> UpdateProduct(int id, [FromBody] CreateProductDto dto)
        {
            var (product, error, isNotFound, isConflict) = await _productService.UpdateProductAsync(id, dto);
            if (error != null)
            {
                if (isNotFound) return NotFound(new { message = error });
                if (isConflict) return Conflict(new { message = error });
                return BadRequest(new { message = error });
            }

            return Ok(product);
        }

        // DELETE: api/Products/5
        [HttpDelete("{id}")]
        [HasPermission(Perm.PRODUCT_DELETE)]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var (_, error, isNotFound, isConflict) = await _productService.DeleteProductAsync(id);
            if (error != null)
            {
                if (isNotFound) return NotFound(new { message = error });
                if (isConflict) return Conflict(new { message = error });
                return BadRequest(new { message = error });
            }

            return NoContent();
        }
    }
}
