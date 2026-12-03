using Lab1Api.Dtos;
using Lab1Api.Entities;
using Lab1Api.Options;
using Lab1Api.Repositories.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Lab1Api.Controllers;

[ApiController]
[Route("api/studios")]
[Produces("application/json")]
public class StudiosController : ControllerBase
{
    private const string StudiosAllCacheKey = "studios_all";

    private readonly IStudioRepository _studioRepository;
    private readonly IGameRepository _gameRepository;
    private readonly IMemoryCache _cache;
    private readonly GameCatalogOptions _options;
    private readonly ILogger<StudiosController> _logger;

    public StudiosController(
        IStudioRepository studioRepository,
        IGameRepository gameRepository,
        IMemoryCache cache,
        IOptionsSnapshot<GameCatalogOptions> options,
        ILogger<StudiosController> logger)
    {
        _studioRepository = studioRepository;
        _gameRepository = gameRepository;
        _cache = cache;
        _options = options.Value;
        _logger = logger;
    }

    // GET: api/studios
    [HttpGet]
    [ProducesResponseType<IEnumerable<StudioOutputDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<StudioOutputDto>>> GetAll()
    {
        if (!_cache.TryGetValue(StudiosAllCacheKey, out List<StudioOutputDto>? studios))
        {
            _logger.LogInformation("Cache MISS for {CacheKey}.", StudiosAllCacheKey);
            var entities = await _studioRepository.GetAllAsync();
            studios = entities.Select(s => s.ToOutputDto()).ToList();

            _cache.Set(StudiosAllCacheKey, studios, TimeSpan.FromSeconds(_options.CacheExpirationSeconds));
            Response.Headers["X-Cache"] = "MISS";
        }
        else
        {
            _logger.LogInformation("Cache HIT for {CacheKey}.", StudiosAllCacheKey);
            Response.Headers["X-Cache"] = "HIT";
        }

        return Ok(studios);
    }

    // GET: api/studios/1
    [HttpGet("{id:int}")]
    [ProducesResponseType<StudioOutputDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudioOutputDto>> GetById(int id)
    {
        var cacheKey = $"studio_{id}";

        if (!_cache.TryGetValue(cacheKey, out StudioOutputDto? studio))
        {
            _logger.LogInformation("Cache MISS for {CacheKey}.", cacheKey);
            var entity = await _studioRepository.FindByIdAsync(id);
            if (entity is null)
                return NotFound($"Studio with ID {id} was not found.");

            studio = entity.ToOutputDto();
            _cache.Set(cacheKey, studio, TimeSpan.FromSeconds(_options.CacheExpirationSeconds));
            Response.Headers["X-Cache"] = "MISS";
        }
        else
        {
            _logger.LogInformation("Cache HIT for {CacheKey}.", cacheKey);
            Response.Headers["X-Cache"] = "HIT";
        }

        return Ok(studio);
    }

    // POST: api/studios
    [HttpPost]
    [ProducesResponseType<StudioOutputDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<StudioOutputDto>> Create([FromBody] StudioInputDto dto)
    {
        var studio = new Studio
        {
            Name = dto.Name.Trim(),
            Country = dto.Country.Trim(),
            FoundedYear = dto.FoundedYear
        };

        await _studioRepository.AddAsync(studio);
        _cache.Remove(StudiosAllCacheKey);

        return CreatedAtAction(nameof(GetById), new { id = studio.Id }, studio.ToOutputDto());
    }

    // PUT: api/studios/1
    [HttpPut("{id:int}")]
    [ProducesResponseType<StudioOutputDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudioOutputDto>> Update(int id, [FromBody] StudioInputDto dto)
    {
        var studio = await _studioRepository.FindByIdAsync(id);
        if (studio is null)
            return NotFound($"Studio with ID {id} was not found.");

        studio.Name = dto.Name.Trim();
        studio.Country = dto.Country.Trim();
        studio.FoundedYear = dto.FoundedYear;

        await _studioRepository.UpdateAsync(studio);
        _cache.Remove(StudiosAllCacheKey);
        _cache.Remove($"studio_{id}");

        return Ok(studio.ToOutputDto());
    }

    // DELETE: api/studios
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteAll()
    {
        if (!_options.AllowBulkDelete)
        {
            _logger.LogWarning("DELETE /api/studios blocked by configuration (AllowBulkDelete = false).");
            return StatusCode(StatusCodes.Status403Forbidden, "Bulk delete is disabled in configuration.");
        }

        await _studioRepository.DeleteAllAsync();
        _cache.Remove(StudiosAllCacheKey);
        _cache.Remove("games_all");

        return NoContent();
    }

    // DELETE: api/studios/1
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteById(int id)
    {
        var studio = await _studioRepository.FindByIdAsync(id);
        if (studio is null)
            return NotFound($"Studio with ID {id} was not found.");

        await _studioRepository.DeleteAsync(studio);
        _cache.Remove(StudiosAllCacheKey);
        _cache.Remove($"studio_{id}");
        _cache.Remove("games_all");

        return NoContent();
    }

    // GET: api/studios/1/games
    [HttpGet("{id:int}/games")]
    [ProducesResponseType<IEnumerable<GameOutputDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<GameOutputDto>>> GetStudioGames(int id)
    {
        if (!await _studioRepository.ExistsAsync(id))
            return NotFound($"Studio with ID {id} was not found.");

        var games = await _gameRepository.GetByStudioIdAsync(id);
        return Ok(games.Select(g => g.ToOutputDto()));
    }
}