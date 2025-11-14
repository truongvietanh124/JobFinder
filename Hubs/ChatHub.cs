using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace JobFinderNet.Hubs
{
    // Yêu cầu người dùng phải đăng nhập mới được kết nối vào Hub
    [Authorize]
    public class ChatHub : Hub
    {
        // Đây là phương thức mà Client (JavaScript) sẽ gọi
        // để gửi tin nhắn cho một người cụ thể
        public async Task SendMessageToUser(string receiverUserId, string message)
        {
            // Context.UserIdentifier chính là ID của người đang gửi
            // (Lấy từ cookie/token. Nhờ [Authorize] nên nó luôn có)
            string senderUserId = Context.UserIdentifier; 

            // Đây là phép thuật của SignalR:
            // Chỉ gửi tin nhắn đến các kết nối (tab, điện thoại)
            // của người dùng có ID là receiverUserId
            await Clients.User(receiverUserId).SendAsync("ReceiveMessage", senderUserId, message);
        }

        public override Task OnConnectedAsync()
        {
            // Bạn có thể thêm logic khi user kết nối
            // (ví dụ: đánh dấu là "online")
            return base.OnConnectedAsync();
        }

        public override Task OnDisconnectedAsync(Exception? exception)
        {
            // Logic khi user ngắt kết nối
            return base.OnDisconnectedAsync(exception);
        }
    }
}