using ProductApi.Application.DTOs;
using ProductApi.Application.Interfaces;
using ProductApi.Domain.Entities;
using ProductApi.Domain.Exceptions;

namespace ProductApi.Application.Services;

public sealed class ProductService : IProductService
{
    private const int MaxPageSize = 100;
    private readonly IProductRepository _products;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public ProductService(IProductRepository products, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _products = products;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<PagedResult<ProductListItemDto>> ListAsync(
        int pageNumber,
        int pageSize,
        string? search,
        CancellationToken cancellationToken)
    {
        pageNumber = Math.Max(pageNumber, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var (items, totalCount) = await _products.ListAsync(pageNumber, pageSize, search, cancellationToken);

        return new PagedResult<ProductListItemDto>(
            items.Select(MapListItem).ToArray(),
            pageNumber,
            pageSize,
            totalCount);
    }

    public async Task<ProductDto> GetAsync(int id, CancellationToken cancellationToken)
    {
        var product = await GetRequiredProductAsync(id, cancellationToken);
        return Map(product);
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken)
    {
        var product = new Product
        {
            ProductName = request.ProductName.Trim(),
            CreatedBy = _currentUser.UserName,
            CreatedOn = DateTime.UtcNow,
            Items = request.Items?.Select(item => new Item { Quantity = item.Quantity }).ToList() ?? new List<Item>()
        };

        await _products.AddAsync(product, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(product);
    }

    public async Task<ProductDto> UpdateAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        var product = await GetRequiredProductAsync(id, cancellationToken);

        product.ProductName = request.ProductName.Trim();
        product.ModifiedBy = _currentUser.UserName;
        product.ModifiedOn = DateTime.UtcNow;

        ReplaceItems(product, request.Items);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(product);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var product = await GetRequiredProductAsync(id, cancellationToken);
        _products.Remove(product);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Product> GetRequiredProductAsync(int id, CancellationToken cancellationToken)
    {
        return await _products.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), id);
    }

    private static void ReplaceItems(Product product, IReadOnlyCollection<UpdateItemRequest>? items)
    {
        product.Items.Clear();

        if (items is null)
        {
            return;
        }

        foreach (var item in items)
        {
            product.Items.Add(new Item
            {
                Id = item.Id.GetValueOrDefault(),
                ProductId = product.Id,
                Quantity = item.Quantity
            });
        }
    }

    private static ProductDto Map(Product product)
    {
        return new ProductDto(
            product.Id,
            product.ProductName,
            product.CreatedBy,
            product.CreatedOn,
            product.ModifiedBy,
            product.ModifiedOn,
            product.Items.Sum(item => item.Quantity));
    }

    private static ProductListItemDto MapListItem(Product product)
    {
        return new ProductListItemDto(
            product.Id,
            product.ProductName,
            product.CreatedOn,
            product.ModifiedOn,
            product.Items.Sum(item => item.Quantity));
    }
}
