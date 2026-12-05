using FCStore.Application.Interfaces.Persistence;
using FCStore.Application.Interfaces.Services;
using FCStore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace FCStore.Infrastructure.Services;

public sealed class StoreSettingsService(IUnitOfWork unitOfWork, IMemoryCache cache) : IStoreSettingsService
{
    private const string CacheKey = "FCStore:StoreSetting";

    public async Task<StoreSetting> GetAsync(CancellationToken cancellationToken = default)
    {
        if (cache.TryGetValue(CacheKey, out StoreSetting? cached) && cached is not null)
        {
            return cached;
        }

        var setting = await unitOfWork.Repository<StoreSetting>().Query()
            .AsNoTracking()
            .OrderBy(s => s.Id)
            .FirstOrDefaultAsync(cancellationToken) ?? new StoreSetting();

        cache.Set(CacheKey, setting, TimeSpan.FromSeconds(60));
        return setting;
    }

    public async Task UpdateAsync(StoreSetting setting, CancellationToken cancellationToken = default)
    {
        var repo = unitOfWork.Repository<StoreSetting>();
        if (setting.Id == 0)
        {
            await repo.AddAsync(setting, cancellationToken);
        }
        else
        {
            repo.Update(setting);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        cache.Remove(CacheKey);
    }
}
