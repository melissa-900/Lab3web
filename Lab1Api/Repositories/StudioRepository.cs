using Lab1Api.Data;
using Lab1Api.Entities;
using Lab1Api.Repositories.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lab1Api.Repositories;

internal class StudioRepository : GenericRepository<Studio, int>, IStudioRepository
{
    public StudioRepository(AppDbContext context, ILogger<StudioRepository> logger) : base(context, logger)
    {
    }

    public Task<bool> ExistsAsync(int id) =>
        _context.Studios.AnyAsync(s => s.Id == id);

    public Task<List<Studio>> FindByIdsAsync(IEnumerable<int> ids)
    {
        var idList = ids.ToList();
        return _context.Studios.Where(s => idList.Contains(s.Id)).ToListAsync();
    }
}