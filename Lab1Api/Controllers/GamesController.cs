using Lab1Api.Dtos;
using Lab1Api.Entities;
using Lab1Api.Options;
using Lab1Api.Repositories.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Lab1Api.Controllers;

[ApiController]
[Route("api/games")]
[Produces("application/json")]
public class GamesController : ControllerBase
{
    private const string GamesAllCacheKey = "games_all";

    private readonly IGameRepository _gameRepository;
    private readonly IStudioRepository _studioRepository;
    private readonly ITagRepository _tagRepository;
    private readonly IMemoryCache _cache;
    private readonly GameCatalogOptions _options;
    private readonly ILogger<GamesController> _logger;

    public GamesController(
        IGameRepository gameRepository,
        IStudioRepository studioRepository,
        ITagRepository tagRepository,
        IMemoryCache cache,
        IOptionsSnapshot<GameCatalogOptions> options,
        ILogger<GamesController> logger)
    {
        _gameRepository = gameRepository;
        _studioRepository = studioRepository;
        _tagRepository = tagRepository;
        _cache = cache;
        _options = options.Value;
        _logger = logger;
    }

    // GET: api/games
    [HttpGet]
    [ProducesResponseType<IEnumerable<GameOutputDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<GameOutputDto>>> GetAll()
    {
        if (!_cache.TryGetValue(GamesAllCacheKey, out List<GameOutputDto>? games))
        {
            _logger.LogInformation("Cache MISS for {CacheKey}.", GamesAllCacheKey);
            var entities = await _gameRepository.GetAllWithDetailsAsync();
            games = entities.Select(g => g.ToOutputDto()).ToList();

            _cache.Set(GamesAllCacheKey, games, TimeSpan.FromSeconds(_options.CacheExpirationSeconds));
            Response.Headers["X-Cache"] = "MISS";
        }
        else
        {
            _logger.LogInformation("Cache HIT for {CacheKey}.", GamesAllCacheKey);
            Response.Headers["X-Cache"] = "HIT";
        }

        // Apply user-facing configuration rules
        IEnumerable<GameOutputDto> result = games!.Where(g => g.Rating >= _options.MinGameRating);
        result = _options.SortGamesByRatingDesc
            ? result.OrderByDescending(g => g.Rating)
            : result.OrderBy(g => g.Id);

        return Ok(result);
    }

    // GET: api/games/1
    [HttpGet("{id:int}")]
    [ProducesResponseType<GameOutputDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GameOutputDto>> GetById(int id)
    {
        var cacheKey = $"game_{id}";

        if (!_cache.TryGetValue(cacheKey, out GameOutputDto? game))
        {
            _logger.LogInformation("Cache MISS for {CacheKey}.", cacheKey);
            var entity = await _gameRepository.FindByIdWithDetailsAsync(id);
            if (entity is null)
                return NotFound($"Game with ID {id} was not found.");

            game = entity.ToOutputDto();
            _cache.Set(cacheKey, game, TimeSpan.FromSeconds(_options.CacheExpirationSeconds));
            Response.Headers["X-Cache"] = "MISS";
        }
        else
        {
            _logger.LogInformation("Cache HIT for {CacheKey}.", cacheKey);
            Response.Headers["X-Cache"] = "HIT";
        }

        return Ok(game);
    }

    // POST: api/games
    [HttpPost]
    [ProducesResponseType<GameOutputDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GameOutputDto>> Create([FromBody] GameInputDto dto)
    {
        var studios = await _studioRepository.FindByIdsAsync(dto.StudioIds);
        var missingStudioIds = dto.StudioIds.Except(studios.Select(s => s.Id)).ToList();
        if (missingStudioIds.Count > 0)
            return NotFound($"Studios not found for IDs: {string.Join(", ", missingStudioIds)}.");

        var tags = await _tagRepository.FindByIdsAsync(dto.TagIds);
        var missingTagIds = dto.TagIds.Except(tags.Select(t => t.Id)).ToList();
        if (missingTagIds.Count > 0)
            return NotFound($"Tags not found for IDs: {string.Join(", ", missingTagIds)}.");

        var game = new Game
        {
            Title = dto.Title.Trim(),
            ReleaseYear = dto.ReleaseYear,
            Rating = dto.Rating,
            Studios = studios,
            Tags = tags
        };

        await _gameRepository.AddAsync(game);
        _cache.Remove(GamesAllCacheKey);

        return CreatedAtAction(nameof(GetById), new { id = game.Id }, game.ToOutputDto());
    }

    // PUT: api/games/1
    [HttpPut("{id:int}")]
    [ProducesResponseType<GameOutputDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GameOutputDto>> Update(int id, [FromBody] GameInputDto dto)
    {
        var game = await _gameRepository.FindByIdWithDetailsAsync(id);
        if (game is null)
            return NotFound($"Game with ID {id} was not found.");

        var studios = await _studioRepository.FindByIdsAsync(dto.StudioIds);
        var missingStudioIds = dto.StudioIds.Except(studios.Select(s => s.Id)).ToList();
        if (missingStudioIds.Count > 0)
            return NotFound($"Studios not found for IDs: {string.Join(", ", missingStudioIds)}.");

        var tags = await _tagRepository.FindByIdsAsync(dto.TagIds);
        var missingTagIds = dto.TagIds.Except(tags.Select(t => t.Id)).ToList();
        if (missingTagIds.Count > 0)
            return NotFound($"Tags not found for IDs: {string.Join(", ", missingTagIds)}.");

        game.Title = dto.Title.Trim();
        game.ReleaseYear = dto.ReleaseYear;
        game.Rating = dto.Rating;

        game.Studios.Clear();
        game.Studios.AddRange(studios);

        game.Tags.Clear();
        game.Tags.AddRange(tags);

        await _gameRepository.UpdateAsync(game);
        _cache.Remove(GamesAllCacheKey);
        _cache.Remove($"game_{id}");

        return Ok(game.ToOutputDto());
    }

    // DELETE: api/games
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteAll()
    {
        if (!_options.AllowBulkDelete)
        {
            _logger.LogWarning("DELETE /api/games blocked by configuration (AllowBulkDelete = false).");
            return StatusCode(StatusCodes.Status403Forbidden, "Bulk delete is disabled in configuration.");
        }

        await _gameRepository.DeleteAllAsync();
        _cache.Remove(GamesAllCacheKey);

        return NoContent();
    }

    // DELETE: api/games/1
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteById(int id)
    {
        var game = await _gameRepository.FindByIdAsync(id);
        if (game is null)
            return NotFound($"Game with ID {id} was not found.");

        await _gameRepository.DeleteAsync(game);
        _cache.Remove(GamesAllCacheKey);
        _cache.Remove($"game_{id}");

        return NoContent();
    }

    // GET: api/games/3/studios
    [HttpGet("{id:int}/studios")]
    [ProducesResponseType<IEnumerable<StudioOutputDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<StudioOutputDto>>> GetGameStudios(int id)
    {
        var game = await _gameRepository.FindByIdWithDetailsAsync(id);
        if (game is null)
            return NotFound($"Game with ID {id} was not found.");

        return Ok(game.Studios.Select(s => s.ToOutputDto()));
    }

    // GET: api/games/1/tags
    [HttpGet("{id:int}/tags")]
    [ProducesResponseType<IEnumerable<TagOutputDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<TagOutputDto>>> GetGameTags(int id)
    {
        var game = await _gameRepository.FindByIdWithDetailsAsync(id);
        if (game is null)
            return NotFound($"Game with ID {id} was not found.");

        return Ok(game.Tags.Select(t => t.ToOutputDto()));
    }
}