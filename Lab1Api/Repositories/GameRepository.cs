using Lab1Api.Data;
using Lab1Api.Entities;
using Lab1Api.Repositories.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Lab1Api.Repositories;

internal class GameRepository : GenericRepository<Game, int>, IGameRepository
{
    public GameRepository(AppDbContext context, ILogger<GameRepository> logger) : base(context, logger)
    {
    }

    public async Task<List<Game>> GetAllWithDetailsAsync()
    {
        _logger.LogInformation("Repository: loading all Games with Studios and Tags from database.");
        return await _context.Games
            .AsNoTracking()
            .Include(g => g.Studios)
            .Include(g => g.Tags)
            .ToListAsync();
    }

    public async Task<Game?> FindByIdWithDetailsAsync(int id)
    {
        _logger.LogInformation("Repository: finding Game with ID {Id} and details.", id);
        var game = await _context.Games
            .Include(g => g.Studios)
            .Include(g => g.Tags)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (game is null)
            _logger.LogWarning("Repository: Game with ID {Id} was not found.", id);

        return game;
    }

    public async Task<List<Game>> GetByStudioIdAsync(int studioId)
    {
        _logger.LogInformation("Repository: loading Games for Studio ID {StudioId}.", studioId);
        return await _context.Games
            .AsNoTracking()
            .Include(g => g.Studios)
            .Include(g => g.Tags)
            .Where(g => g.Studios.Any(s => s.Id == studioId))
            .ToListAsync();
    }

    public async Task<List<Game>> GetByTagIdAsync(int tagId)
    {
        _logger.LogInformation("Repository: loading Games for Tag ID {TagId}.", tagId);
        return await _context.Games
            .AsNoTracking()
            .Include(g => g.Studios)
            .Include(g => g.Tags)
            .Where(g => g.Tags.Any(t => t.Id == tagId))
            .ToListAsync();
    }
}