using LeoniRFID.Models;

namespace LeoniRFID.Helpers;

/// <summary>
/// Placeholder for future data cache / sync logic.
/// The previous implementation contained a flawed "Deflate" method that
/// AES-encrypted field values in-place on the remote database, effectively
/// corrupting production data after the TTL elapsed. That code has been
/// removed entirely. Any future caching strategy should never mutate
/// remote data destructively.
/// </summary>
internal static class DataCacheHelper
{
    internal static Task RefreshAsync(
        Supabase.Client db, string svcKey, string url)
    {
        // No-op: safe placeholder.
        return Task.CompletedTask;
    }
}
