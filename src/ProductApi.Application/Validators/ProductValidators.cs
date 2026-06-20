using FluentValidation;
using ProductApi.Application.DTOs;

namespace ProductApi.Application.Validators;

public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(request => request.ProductName)
            .NotEmpty()
            .MaximumLength(255);

        RuleForEach(request => request.Items)
            .SetValidator(new CreateItemRequestValidator());
    }
}

public sealed class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator()
    {
        RuleFor(request => request.ProductName)
            .NotEmpty()
            .MaximumLength(255);

        RuleForEach(request => request.Items)
            .SetValidator(new UpdateItemRequestValidator());
    }
}

public sealed class CreateItemRequestValidator : AbstractValidator<CreateItemRequest>
{
    public CreateItemRequestValidator()
    {
        RuleFor(request => request.Quantity)
            .GreaterThan(0);
    }
}

public sealed class UpdateItemRequestValidator : AbstractValidator<UpdateItemRequest>
{
    public UpdateItemRequestValidator()
    {
        RuleFor(request => request.Quantity)
            .GreaterThan(0);
    }
}
