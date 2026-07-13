using System.Collections.Generic;
using System.Threading.Tasks;
using Domain.Entities;

namespace Application.Interfaces;

public interface IItemRepository
{
    Task<IEnumerable<Item>> GetByProductIdAsync(int productId);
    Task AddRangeAsync(IEnumerable<Item> items);
    void DeleteRange(IEnumerable<Item> items);
}

