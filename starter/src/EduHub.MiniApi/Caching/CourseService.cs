
using System.Text.Json;
using EduHub.MiniApi.Data;
using Microsoft.Extensions.Caching.Distributed;

namespace EduHub.MiniApi.Caching;

/// <summary>Result of a cached read: the data plus whether it came from the cache (HIT) or the database (MISS).</summary>
public record CourseListResult(IReadOnlyList<CourseDto> Courses, bool FromCache);

/// <summary>
/// Cache-aside for the course list. The key in Redis is "eduhub:courses:list"
/// ("eduhub:" is the InstanceName prefix set in Program.cs).
/// </summary>
public sealed class CourseService(IEduHubRepository repo, IDistributedCache cache, ILogger<CourseService> logger)
{
    public const string ListKey = "courses:list";

    /// <summary>Short TTL: the list contains seat counts. Writes also remove the key (see InvalidateAsync).</summary>
    public static readonly TimeSpan Ttl = TimeSpan.FromSeconds(60);

    public async Task<CourseListResult> GetCoursesAsync(CancellationToken ct = default)
    {
        // 1. Look in the cache first.
        var cacheAvailable = true;
        try
        {
            var json = await cache.GetStringAsync(ListKey, ct);
            if (json is not null)
                return new CourseListResult(JsonSerializer.Deserialize<List<CourseDto>>(json)!, FromCache: true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Redis is only a speed-up: if it is down we still answer from the database.
            logger.LogWarning(ex, "Cache read failed for {Key}; falling back to the database", ListKey);
            cacheAvailable = false;
        }

        // 2. MISS: read the database, then 3. store the result with a TTL.
        var courses = await repo.GetCoursesAsync(ct);
        if (!cacheAvailable)
            return new CourseListResult(courses, FromCache: false);

        try
        {
            await cache.SetStringAsync(ListKey, JsonSerializer.Serialize(courses),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = Ttl }, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Cache write failed for {Key}", ListKey);
        }

        return new CourseListResult(courses, FromCache: false);
    }

    /// <summary>Call after the database write succeeded: the next read is a MISS and loads fresh data.</summary>
    public async Task InvalidateAsync(CancellationToken ct = default)
    {
        try
        {
            await cache.RemoveAsync(ListKey, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The TTL still limits how long a stale list can live.
            logger.LogWarning(ex, "Cache invalidation failed for {Key}; stale data expires after {Ttl}", ListKey, Ttl);
        }
    }
}
