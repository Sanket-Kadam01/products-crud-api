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

    public ProductService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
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

    public async Task<ProductDto> CreateProductAsync(CreateProductDto createProductDto, string createdBy)
    {
        var product = _mapper.Map<Product>(createProductDto);
        product.CreatedBy = createdBy;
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

    public async Task UpdateProductAsync(int id, UpdateProductDto updateProductDto, string modifiedBy)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(id, includeItems: true, asNoTracking: false);
        if (product == null)
        {
            throw new NotFoundException("Product", id);
        }

        // Update main properties
        product.ProductName = updateProductDto.ProductName;
        product.ModifiedBy = modifiedBy;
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

