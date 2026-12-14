using CustomADODataService.Data;
using CustomADODataService.Models;
using Microsoft.Extensions.Caching.Memory;

namespace CustomADODataService.Services;

public class ProductService : IProductService
{
    private const string AllProductsCacheKey = "products_all";
    private readonly IProductRepository _repository;
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _cacheDuration;

    public ProductService(
        IProductRepository repository,
        IMemoryCache cache,
        IConfiguration configuration)
    {
        _repository = repository;
        _cache = cache;
        var minutes = configuration.GetValue<int?>("Cache:ExpirationMinutes") ?? 5;
        _cacheDuration = TimeSpan.FromMinutes(Math.Max(1, minutes));
    }

    public async Task<List<Product>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetValue(AllProductsCacheKey, out List<Product>? cached) && cached is not null)
            return cached;

        var products = await _repository.GetAllAsync(cancellationToken);
        _cache.Set(AllProductsCacheKey, products, _cacheDuration);
        return products;
    }

    public Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        _repository.GetByIdAsync(id, cancellationToken);

    public async Task<int> CreateAsync(Product product, CancellationToken cancellationToken = default)
    {
        var id = await _repository.CreateAsync(product, cancellationToken);
        _cache.Remove(AllProductsCacheKey);
        return id;
    }

    public async Task<int> CreateWithAuditAsync(Product product, CancellationToken cancellationToken = default)
    {
        var id = await _repository.CreateWithAuditAsync(product, "Product created", cancellationToken);
        _cache.Remove(AllProductsCacheKey);
        return id;
    }

    public async Task<bool> UpdateAsync(Product product, CancellationToken cancellationToken = default)
    {
        var updated = await _repository.UpdateAsync(product, cancellationToken);
        if (updated) _cache.Remove(AllProductsCacheKey);
        return updated;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var deleted = await _repository.DeleteAsync(id, cancellationToken);
        if (deleted) _cache.Remove(AllProductsCacheKey);
        return deleted;
    }
}
