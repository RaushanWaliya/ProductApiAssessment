using Microsoft.EntityFrameworkCore;
using ProductApi.Application.Interfaces;
using ProductApi.Domain.Entities;

namespace ProductApi.Infrastructure.Data.Repositories;

public sealed class ProductRepository : IProductRepository
{
    private readonly ApplicationDbContext _context;

    public ProductRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<(IReadOnlyCollection<Product> Items, int TotalCount)> ListAsync(
        int pageNumber,
        int pageSize,
        string? search,
        CancellationToken cancellationToken)
    {
        var query = _context.Products
            .AsNoTracking()
            .Include(product => product.Items)
            .OrderBy(product => product.Id)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim();
            query = query.Where(product => product.ProductName.Contains(normalizedSearch));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToArrayAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return _context.Products
            .Include(product => product.Items)
            .FirstOrDefaultAsync(product => product.Id == id, cancellationToken);
    }

    public Task AddAsync(Product product, CancellationToken cancellationToken)
    {
        return _context.Products.AddAsync(product, cancellationToken).AsTask();
    }

    public void Remove(Product product)
    {
        _context.Products.Remove(product);
    }
}
