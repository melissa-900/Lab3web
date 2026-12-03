using Lab1Api.Data;
using Lab1Api.Entities;
using Lab1Api.Repositories.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lab1Api.Repositories;

internal class TagRepository : GenericRepository<Tag, int>, ITagRepository
{
    public TagRepository(AppDbContext context, ILogger<TagRepository> logger) : base(context, logger)
    {
    }

    public Task<bool> ExistsAsync(int id) =>
        _context.Tags.AnyAsync(t => t.Id == id);

    public Task<bool> ExistsByNameAsync(string name, int? excludeId = null)
    {
        var normalized = name.Trim().ToLower();
        return _context.Tags.AnyAsync(t =>
            t.Name.ToLower() == normalized &&
            (!excludeId.HasValue || t.Id != excludeId.Value));
    }

    public Task<List<Tag>> FindByIdsAsync(IEnumerable<int> ids)
    {
        var idList = ids.ToList();
        return _context.Tags.Where(t => idList.Contains(t.Id)).ToListAsync();
    }
}