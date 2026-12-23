namespace UsenetDesk.Core.Settings {
    public interface ISettingsStore {
        Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken);

        Task SetAsync<T>(string key, T value, CancellationToken cancellationToken);

        Task RemoveAsync(string key, CancellationToken cancellationToken);

        Task<IReadOnlyDictionary<string, string>> GetAllAsync(CancellationToken cancellationToken);
    }
}
