using Microsoft.AspNetCore.SignalR;

namespace TARge25Shop.Hubs
{
    public class ChatHub : Hub
    {
        // Saadame sõnumi kõikidele ühendatud kasutajatele
        public async Task SendMessage(string user, string message)
        {
            await Clients.All.SendAsync(
                "ReceiveMessage", user, message);
        }
    }
}