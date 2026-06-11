using Microsoft.AspNetCore.SignalR;

namespace GatewayService
{
    public class RideNotificationHub : Hub
    {
        public async Task NotifyUserAboutRide(string userId, string message)
        {
            await Clients.User(userId).SendAsync("ReceiveRideNotification", message);
        }
    }
}
