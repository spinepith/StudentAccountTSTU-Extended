using System.Threading.Tasks;

namespace StudentAccountTSTU.Services.Notifications;

public interface INotificationService {
    Task ShowNotificationAsync(string title, string message);
}
