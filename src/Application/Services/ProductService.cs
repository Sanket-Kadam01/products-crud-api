using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using FluentValidation;
using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;
using Domain.Exceptions;
using ValidationException = Domain.Exceptions.ValidationException;

namespace Application.Services;

public class ProductService : IProductService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateProductDto> _createValidator;
    private readonly IValidator<UpdateProductDto> _updateValidator;

    public ProductService(
        IUnitOfWork unitOfWork, 
        IMapper mapper, 
        IValidator<CreateProductDto> createValidator, 
        IValidator<UpdateProductDto> updateValidator)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<PagedResult<ProductDto>> GetPagedProductsAsync(int pageNumber, int pageSize)
    {
        // Enforce valid page boundaries
        if (pageNumber <= 0) pageNumber = 1;
        if (pageSize <= 0) pageSize = 10;

        var (items, totalCount) = await _unitOfWork.Products.GetPagedAsync(pageNumber, pageSize);
        var dtos = _mapper.Map<List<ProductDto>>(items);

        return new PagedResult<ProductDto>(dtos, totalCount, pageNumber, pageSize);
    }

    public async Task<ProductDto> GetProductByIdAsync(int id)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(id, includeItems: true);
        if (product == null)
        {
            throw new NotFoundException("Product", id);
        }

        return _mapper.Map<ProductDto>(product);
    }

    public async Task<ProductDto> CreateProductAsync(CreateProductDto createProductDto)
    {
        var validationResult = await _createValidator.ValidateAsync(createProductDto);
        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
            throw new ValidationException(errors);
        }

        var product = _mapper.Map<Product>(createProductDto);
        product.CreatedOn = DateTime.UtcNow;

        // Clear any ID/FK tracking fields in mapped sub-items so SQL Server generates them correctly
        if (product.Items != null)
        {
            foreach (var item in product.Items)
            {
                item.Id = 0;
                item.ProductId = 0;
            }
        }

        await _unitOfWork.Products.AddAsync(product);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<ProductDto>(product);
    }

    public async Task UpdateProductAsync(int id, UpdateProductDto updateProductDto)
    {
        var validationResult = await _updateValidator.ValidateAsync(updateProductDto);
        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
            throw new ValidationException(errors);
        }

        var product = await _unitOfWork.Products.GetByIdAsync(id, includeItems: true, asNoTracking: false);
        if (product == null)
        {
            throw new NotFoundException("Product", id);
        }

        // Update main properties
        product.ProductName = updateProductDto.ProductName;
        product.ModifiedBy = updateProductDto.ModifiedBy;
        product.ModifiedOn = DateTime.UtcNow;

        // Delete old items
        _unitOfWork.Items.DeleteRange(product.Items);

        // Map and insert new items
        var newItems = _mapper.Map<List<Item>>(updateProductDto.Items);
        foreach (var item in newItems)
        {
            item.Id = 0;
            item.ProductId = product.Id;
        }
        product.Items = newItems;

        _unitOfWork.Products.Update(product);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteProductAsync(int id)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(id, includeItems: true, asNoTracking: false);
        if (product == null)
        {
            throw new NotFoundException("Product", id);
        }

        _unitOfWork.Products.Delete(product);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<IEnumerable<ItemDto>> GetItemsByProductIdAsync(int productId)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(productId);
        if (product == null)
        {
            throw new NotFoundException("Product", productId);
        }

        var items = await _unitOfWork.Items.GetByProductIdAsync(productId);
        return _mapper.Map<IEnumerable<ItemDto>>(items);
    }
}

