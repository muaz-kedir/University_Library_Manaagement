namespace Library.Application.Interfaces;

public interface INotificationService
{
    /// <summary>Attempts each currently pending notification no more than once per invocation.</summary>
    Task<int> ProcessPendingAsync(CancellationToken cancellationToken = default);
}
