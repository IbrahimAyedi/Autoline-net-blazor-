using System.Collections.Concurrent;

namespace AutoLineClient.Services
{   public interface ILocalStorageService
    {
        Task SetItemAsync(string key, string value);
        Task<string?> GetItemAsync(string key);
        Task RemoveItemAsync(string key);
        Task ClearAsync();
    }

    public class LocalStorageService : ILocalStorageService
    {
        private static readonly ConcurrentDictionary<string, string> _store = new();

        public Task SetItemAsync(string key, string value)
        {
            if (key is null) throw new ArgumentNullException(nameof(key));
            _store[key] = value ?? string.Empty;
            return Task.CompletedTask;
        }

        public Task<string?> GetItemAsync(string key)
        {
            if (key is null) throw new ArgumentNullException(nameof(key));
            return Task.FromResult(_store.TryGetValue(key, out var v) ? v : null);
        }

        public Task RemoveItemAsync(string key)
        {
            if (key is null) throw new ArgumentNullException(nameof(key));
            _store.TryRemove(key, out _);
            return Task.CompletedTask;
        }

        public Task ClearAsync()
        {
            _store.Clear();
            return Task.CompletedTask;
        }
    }
}

