using Lab1Api.Dtos;
using Lab1Api.Entities;
using Lab1Api.Options;
using Lab1Api.Repositories.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Lab1Api.Controllers;

[ApiController]
[Route("api/tags")]
[Produces("application/json")]
public class TagsController : ControllerBase
{
    private const string TagsAllCacheKey = "tags_all";

    private readonly ITagRepository _tagRepository;
    private readonly IGameRepository _gameRepository;
    private readonly IMemoryCache _cache;
    private readonly GameCatalogOptions _options;
    private readonly ILogger<TagsController> _logger;

    public TagsController(
        ITagRepository tagRepository,
        IGameRepository gameRepository,
        IMemoryCache cache,
        IOptionsSnapshot<GameCatalogOptions> options,
        ILogger<TagsController> logger)
    {
        _tagRepository = tagRepository;
        _gameRepository = gameRepository;
        _cache = cache;
        _options = options.Value;
        _logger = logger;
    }

    // GET: api/tags
    [HttpGet]
    [ProducesResponseType<IEnumerable<TagOutputDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<TagOutputDto>>> GetAll()
    {
        if (!_cache.TryGetValue(TagsAllCacheKey, out List<TagOutputDto>? tags))
        {
            _logger.LogInformation("Cache MISS for {CacheKey}.", TagsAllCacheKey);
            var entities = await _tagRepository.GetAllAsync();
            tags = entities.Select(t => t.ToOutputDto()).ToList();

            _cache.Set(TagsAllCacheKey, tags, TimeSpan.FromSeconds(_options.CacheExpirationSeconds));
            Response.Headers["X-Cache"] = "MISS";
        }
        else
        {
            _logger.LogInformation("Cache HIT for {CacheKey}.", TagsAllCacheKey);
            Response.Headers["X-Cache"] = "HIT";
        }

        return Ok(tags);
    }

    // GET: api/tags/1
    [HttpGet("{id:int}")]
    [ProducesResponseType<TagOutputDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TagOutputDto>> GetById(int id)
    {
        var cacheKey = $"tag_{id}";

        if (!_cache.TryGetValue(cacheKey, out TagOutputDto? tag))
        {
            _logger.LogInformation("Cache MISS for {CacheKey}.", cacheKey);
            var entity = await _tagRepository.FindByIdAsync(id);
            if (entity is null)
                return NotFound($"Tag with ID {id} was not found.");

            tag = entity.ToOutputDto();
            _cache.Set(cacheKey, tag, TimeSpan.FromSeconds(_options.CacheExpirationSeconds));
            Response.Headers["X-Cache"] = "MISS";
        }
        else
        {
            _logger.LogInformation("Cache HIT for {CacheKey}.", cacheKey);
            Response.Headers["X-Cache"] = "HIT";
        }

        return Ok(tag);
    }

    // POST: api/tags
    [HttpPost]
    [ProducesResponseType<TagOutputDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TagOutputDto>> Create([FromBody] TagInputDto dto)
    {
        var normalizedName = dto.Name.Trim();
        if (await _tagRepository.ExistsByNameAsync(normalizedName))
            return Conflict($"Tag '{normalizedName}' already exists.");

        var tag = new Tag
        {
            Name = normalizedName,
            Category = dto.Category.Trim()
        };

        await _tagRepository.AddAsync(tag);
        _cache.Remove(TagsAllCacheKey);

        return CreatedAtAction(nameof(GetById), new { id = tag.Id }, tag.ToOutputDto());
    }

    // PUT: api/tags/1
    [HttpPut("{id:int}")]
    [ProducesResponseType<TagOutputDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TagOutputDto>> Update(int id, [FromBody] TagInputDto dto)
    {
        var tag = await _tagRepository.FindByIdAsync(id);
        if (tag is null)
            return NotFound($"Tag with ID {id} was not found.");

        var normalizedName = dto.Name.Trim();
        if (await _tagRepository.ExistsByNameAsync(normalizedName, excludeId: id))
            return Conflict($"Tag '{normalizedName}' already exists.");

        tag.Name = normalizedName;
        tag.Category = dto.Category.Trim();

        await _tagRepository.UpdateAsync(tag);
        _cache.Remove(TagsAllCacheKey);
        _cache.Remove($"tag_{id}");

        return Ok(tag.ToOutputDto());
    }

    // DELETE: api/tags
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteAll()
    {
        if (!_options.AllowBulkDelete)
        {
            _logger.LogWarning("DELETE /api/tags blocked by configuration (AllowBulkDelete = false).");
            return StatusCode(StatusCodes.Status403Forbidden, "Bulk delete is disabled in configuration.");
        }

        await _tagRepository.DeleteAllAsync();
        _cache.Remove(TagsAllCacheKey);
        _cache.Remove("games_all");

        return NoContent();
    }

    // DELETE: api/tags/1
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteById(int id)
    {
        var tag = await _tagRepository.FindByIdAsync(id);
        if (tag is null)
            return NotFound($"Tag with ID {id} was not found.");

        await _tagRepository.DeleteAsync(tag);
        _cache.Remove(TagsAllCacheKey);
        _cache.Remove($"tag_{id}");
        _cache.Remove("games_all");

        return NoContent();
    }

    // GET: api/tags/1/games
    [HttpGet("{id:int}/games")]
    [ProducesResponseType<IEnumerable<GameOutputDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<GameOutputDto>>> GetTagGames(int id)
    {
        if (!await _tagRepository.ExistsAsync(id))
            return NotFound($"Tag with ID {id} was not found.");

        var games = await _gameRepository.GetByTagIdAsync(id);
        return Ok(games.Select(g => g.ToOutputDto()));
    }
}