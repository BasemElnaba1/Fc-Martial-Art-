namespace FCStore.Application.Interfaces.Services;

public interface IFileStorageService
{
    Task<string> SaveFileAsync(Stream content, string fileName, string folder, CancellationToken cancellationToken = default);
    Task DeleteFileAsync(string relativeUrl, CancellationToken cancellationToken = default);
}
