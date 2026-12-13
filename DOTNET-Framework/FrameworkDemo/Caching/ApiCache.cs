using System;
using System.Runtime.Caching;

namespace FrameworkDemo.Caching
{
    public static class ApiCache
    {
        public const string PublishedArticlesListKey = "articles:published:list";
        public const string AuthorsListKey = "authors:list";
        
        // Each published article gets a separate cache entry
        public static string PublishedArticleKey(Guid articleId)
        {
            return "articles:published:" + articleId.ToString();
        }

        // Cache published articles belonging to a specific author.
        public static string PublishedArticlesByAuthorKey(string username)
        {
            return "articles:published:author:" +
                   username.Trim().ToLowerInvariant();
        }

        // the default in-memory cache shared within this application process.
        private static readonly MemoryCache Cache = MemoryCache.Default;

        // Retrieve a cache value.
        // Return null if the key is missing, expired, or the stored value is not of the requested reference type.
        // The where T : class constraint allows the helper to work with reference types such as List<Article> and List<Author>.
        // The as T conversion returns null if the cache entry is unavailable or has an incompatible type.
        public static T Get<T>(string key) where T: class
        {
            return Cache.Get(key) as T;
        }

        // Store or replace a cached values with a fixed expiration time.
        public static void Set<T>(string key, T value, TimeSpan expiration) where T: class
        {
            CacheItemPolicy policy = new CacheItemPolicy();

            // add expiration time
            // Gets the current Coordinated Universal Time (UTC)
            policy.AbsoluteExpiration = DateTimeOffset.UtcNow.Add(expiration);

            Cache.Set(key, value, policy);
        }

        // Remove a specific entry after its underyling data changes
        public static void Remove(string key)
        {
            Cache.Remove(key);
        }
    }
}
