using System.Threading.Tasks;

namespace StudentAccountTSTU.Services.Notifications;

public sealed class NoOpNotificationService : INotificationService {
    public Task ShowNotificationAsync(string title, string message) => Task.CompletedTask;
}
