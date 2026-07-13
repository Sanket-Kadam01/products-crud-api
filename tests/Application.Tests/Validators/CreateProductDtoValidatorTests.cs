using Xunit;
using Application.DTOs;
using Application.Validators;
using System.Collections.Generic;
using System.Linq;

namespace Application.Tests.Validators;

public class CreateProductDtoValidatorTests
{
    private readonly CreateProductDtoValidator _validator;

    public CreateProductDtoValidatorTests()
    {
        _validator = new CreateProductDtoValidator();
    }

    [Fact]
    public void Should_Have_Error_When_ProductName_Is_Empty()
    {
        // Arrange
        var dto = new CreateProductDto { ProductName = "" };

        // Act
        var result = _validator.Validate(dto);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "ProductName" && e.ErrorMessage.Contains("required"));
    }

    [Fact]
    public void Should_Have_Error_When_ProductName_Exceeds_255_Characters()
    {
        // Arrange
        var dto = new CreateProductDto { ProductName = new string('A', 256) };

        // Act
        var result = _validator.Validate(dto);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "ProductName" && e.ErrorMessage.Contains("exceed"));
    }

    [Fact]
    public void Should_Have_Error_When_Item_Quantity_Is_Zero_Or_Less()
    {
        // Arrange
        var dto = new CreateProductDto
        {
            ProductName = "Test Product",
            Items = new List<CreateItemDto>
            {
                new CreateItemDto { Quantity = 0 },
                new CreateItemDto { Quantity = -5 }
            }
        };

        // Act
        var result = _validator.Validate(dto);

        // Assert
        Assert.False(result.IsValid);
        Assert.Equal(2, result.Errors.Count(e => e.PropertyName.StartsWith("Items") && e.ErrorMessage.Contains("greater than 0")));
    }

    [Fact]
    public void Should_Not_Have_Error_When_Dto_Is_Valid()
    {
        // Arrange
        var dto = new CreateProductDto
        {
            ProductName = "Test Product",
            Items = new List<CreateItemDto>
            {
                new CreateItemDto { Quantity = 10 }
            }
        };

        // Act
        var result = _validator.Validate(dto);

        // Assert
        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }
}
