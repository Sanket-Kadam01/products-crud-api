using System;
using System.Threading.Tasks;
using Xunit;
using Moq;
using AutoMapper;
using Application.DTOs;
using Application.Interfaces;
using Application.Services;
using Domain.Entities;

namespace Application.Tests.Services;

public class ProductServiceTests
{
    private readonly Mock<IUnitOfWork> _mockUow;
    private readonly Mock<IMapper> _mockMapper;
    private readonly ProductService _service;

    public ProductServiceTests()
    {
        _mockUow = new Mock<IUnitOfWork>();
        _mockMapper = new Mock<IMapper>();
        _service = new ProductService(_mockUow.Object, _mockMapper.Object);
    }

    [Fact]
    public async Task CreateProductAsync_Should_Save_Product_And_Return_Dto()
    {
        // Arrange
        var createDto = new CreateProductDto { ProductName = "New Product" };
        var productEntity = new Product { Id = 0, ProductName = "New Product" };
        var savedProductEntity = new Product { Id = 1, ProductName = "New Product", CreatedBy = "AdminUser", CreatedOn = DateTime.UtcNow };
        var expectedDto = new ProductDto { Id = 1, ProductName = "New Product" };

        _mockMapper.Setup(m => m.Map<Product>(createDto)).Returns(productEntity);
        _mockMapper.Setup(m => m.Map<ProductDto>(productEntity)).Returns(expectedDto);
        
        _mockUow.Setup(u => u.Products.AddAsync(productEntity)).Returns(Task.CompletedTask);
        _mockUow.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        // Act
        var result = await _service.CreateProductAsync(createDto, "AdminUser");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(expectedDto.Id, result.Id);
        Assert.Equal(expectedDto.ProductName, result.ProductName);

        _mockMapper.Verify(m => m.Map<Product>(createDto), Times.Once);
        _mockUow.Verify(u => u.Products.AddAsync(productEntity), Times.Once);
        _mockUow.Verify(u => u.SaveChangesAsync(), Times.Once);
    }
}
