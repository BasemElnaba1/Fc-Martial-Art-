namespace FCStore.Application.Interfaces.Services;

public interface IAbandonedCartJob
{
    Task ProcessAbandonedCartsAsync(CancellationToken cancellationToken = default);
}
