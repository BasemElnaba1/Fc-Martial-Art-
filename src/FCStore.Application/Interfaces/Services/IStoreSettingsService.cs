using FCStore.Domain.Entities;

namespace FCStore.Application.Interfaces.Services;

public interface IStoreSettingsService
{
    Task<StoreSetting> GetAsync(CancellationToken cancellationToken = default);
    Task UpdateAsync(StoreSetting setting, CancellationToken cancellationToken = default);
}
