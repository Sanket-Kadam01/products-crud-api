using System.Collections.Generic;
using System.Threading.Tasks;
using Application.Common;
using Application.DTOs;

namespace Application.Interfaces;

public interface IProductService
{
    Task<PagedResult<ProductDto>> GetPagedProductsAsync(int pageNumber, int pageSize);
    Task<ProductDto> GetProductByIdAsync(int id);
    Task<ProductDto> CreateProductAsync(CreateProductDto createProductDto, string createdBy);
    Task UpdateProductAsync(int id, UpdateProductDto updateProductDto, string modifiedBy);
    Task DeleteProductAsync(int id);
    Task<IEnumerable<ItemDto>> GetItemsByProductIdAsync(int productId);
}

