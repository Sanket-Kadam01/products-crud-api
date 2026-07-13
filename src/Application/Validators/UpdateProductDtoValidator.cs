using FluentValidation;
using Application.DTOs;

namespace Application.Validators;

public class UpdateProductDtoValidator : AbstractValidator<UpdateProductDto>
{
    public UpdateProductDtoValidator()
    {
        RuleFor(p => p.ProductName)
            .NotEmpty().WithMessage("Product Name is required.")
            .MaximumLength(255).WithMessage("Product Name must not exceed 255 characters.");

        RuleForEach(p => p.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Quantity)
                .GreaterThan(0).WithMessage("Quantity must be greater than 0.");
        });
    }
}

