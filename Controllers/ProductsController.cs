using CustomADODataService.Models;
using CustomADODataService.Services;
using Microsoft.AspNetCore.Mvc;

namespace CustomADODataService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _service;

    public ProductsController(IProductService service) => _service = service;

    // GET: api/products
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Product>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _service.GetAllAsync(cancellationToken));

    // GET: api/products/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Product>> GetById(int id, CancellationToken cancellationToken)
    {
        var product = await _service.GetByIdAsync(id, cancellationToken);
        return product is null ? NotFound(new { message = "Product not found." }) : Ok(product);
    }

    // POST: api/products
    [HttpPost]
    public async Task<ActionResult> Create(
        [FromBody] CreateProductRequest request, CancellationToken cancellationToken)
    {
        var product = ToProduct(request);
        var id = await _service.CreateAsync(product, cancellationToken);
        product.ProductId = id;
        return CreatedAtAction(nameof(GetById), new { id }, product);
    }

    // POST: api/products/with-audit
    // Demonstrates an atomic transaction across Products and ProductAudit.
    [HttpPost("with-audit")]
    public async Task<ActionResult> CreateWithAudit(
        [FromBody] CreateProductRequest request, CancellationToken cancellationToken)
    {
        var product = ToProduct(request);
        var id = await _service.CreateWithAuditAsync(product, cancellationToken);
        product.ProductId = id;
        return CreatedAtAction(nameof(GetById), new { id }, product);
    }

    // PUT: api/products/1
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id, [FromBody] CreateProductRequest request, CancellationToken cancellationToken)
    {
        var product = ToProduct(request);
        product.ProductId = id;
        var updated = await _service.UpdateAsync(product, cancellationToken);
        return updated ? NoContent() : NotFound(new { message = "Product not found." });
    }

    // DELETE: api/products/1
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await _service.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound(new { message = "Product not found." });
    }

    private static Product ToProduct(CreateProductRequest request) => new()
    {
        ProductName = request.ProductName,
        Category = request.Category,
        Price = request.Price,
        Stock = request.Stock
    };
}
