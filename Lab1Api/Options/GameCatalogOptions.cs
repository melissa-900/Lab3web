namespace Lab1Api.Options;

public class GameCatalogOptions
{
    public bool AllowBulkDelete { get; set; } = false;
    public double MinGameRating { get; set; } = 0.0;
    public bool SortGamesByRatingDesc { get; set; } = true;
    public int CacheExpirationSeconds { get; set; } = 60;
}