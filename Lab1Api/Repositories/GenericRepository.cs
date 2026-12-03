using Lab1Api.Data;
using Lab1Api.Repositories.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lab1Api.Repositories;

internal abstract class GenericRepository<TEntity, TKey> : IGenericRepository<TEntity, TKey>
    where TEntity : class
{
    protected readonly AppDbContext _context;
    protected readonly ILogger _logger;
    private readonly string _entityName = typeof(TEntity).Name;

    protected GenericRepository(AppDbContext context, ILogger logger)
    {
        _context = context;
        _logger = logger;
    }

    public virtual async Task<List<TEntity>> GetAllAsync()
    {
        _logger.LogInformation("Repository: loading all {Entity} records from database.", _entityName);
        return await _context.Set<TEntity>().AsNoTracking().ToListAsync();
    }

    public virtual async Task<TEntity?> FindByIdAsync(TKey key)
    {
        _logger.LogInformation("Repository: finding {Entity} with ID {Id}.", _entityName, key);
        var entity = await _context.Set<TEntity>().FindAsync(key);
        if (entity is null)
            _logger.LogWarning("Repository: {Entity} with ID {Id} was not found.", _entityName, key);

        return entity;
    }

    public virtual async Task AddAsync(TEntity entity)
    {
        _logger.LogInformation("Repository: adding new {Entity}.", _entityName);
        _context.Set<TEntity>().Add(entity);
        await _context.SaveChangesAsync();
    }

    public virtual async Task UpdateAsync(TEntity entity)
    {
        _logger.LogInformation("Repository: updating {Entity}.", _entityName);
        if (_context.Entry(entity).State == EntityState.Detached)
            _context.Set<TEntity>().Update(entity);

        await _context.SaveChangesAsync();
    }

    public virtual async Task DeleteAsync(TEntity entity)
    {
        _logger.LogInformation("Repository: deleting {Entity}.", _entityName);
        _context.Set<TEntity>().Remove(entity);
        await _context.SaveChangesAsync();
    }

    public virtual async Task DeleteAllAsync()
    {
        _logger.LogWarning("Repository: deleting all {Entity} records.", _entityName);
        await _context.Set<TEntity>().ExecuteDeleteAsync();
    }
}