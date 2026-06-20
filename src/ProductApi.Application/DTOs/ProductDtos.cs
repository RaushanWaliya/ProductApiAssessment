namespace ProductApi.Application.DTOs;

public sealed record ProductDto(
    int Id,
    string ProductName,
    string CreatedBy,
    DateTime CreatedOn,
    string? ModifiedBy,
    DateTime? ModifiedOn,
    int TotalQuantity);

public sealed record ProductListItemDto(
    int Id,
    string ProductName,
    DateTime CreatedOn,
    DateTime? ModifiedOn,
    int TotalQuantity);

public sealed record CreateProductRequest(
    string ProductName,
    IReadOnlyCollection<CreateItemRequest>? Items);

public sealed record UpdateProductRequest(
    string ProductName,
    IReadOnlyCollection<UpdateItemRequest>? Items);

public sealed record CreateItemRequest(int Quantity);

public sealed record UpdateItemRequest(int? Id, int Quantity);

public sealed record PagedResult<T>(
    IReadOnlyCollection<T> Items,
    int PageNumber,
    int PageSize,
    int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}
