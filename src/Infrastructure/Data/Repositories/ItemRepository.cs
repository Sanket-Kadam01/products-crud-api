using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Application.Interfaces;
using Domain.Entities;

namespace Infrastructure.Data.Repositories;

public class ItemRepository : IItemRepository
{
    private readonly ApplicationDbContext _context;

    public ItemRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Item>> GetByProductIdAsync(int productId)
    {
        return await _context.Items
            .AsNoTracking()
            .Where(i => i.ProductId == productId)
            .ToListAsync();
    }

    public async Task AddRangeAsync(IEnumerable<Item> items)
    {
        await _context.Items.AddRangeAsync(items);
    }

    public void DeleteRange(IEnumerable<Item> items)
    {
        _context.Items.RemoveRange(items);
    }
}

