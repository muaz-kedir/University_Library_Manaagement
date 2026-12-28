namespace Library.Application.Interfaces;

/// <summary>Marks overdue loan items and persists reminders due on the library calendar date.</summary>
public interface IOverdueProcessingService
{
    Task<int> ProcessAsync(CancellationToken cancellationToken = default);
}
