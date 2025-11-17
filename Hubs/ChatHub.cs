using JobFinderNet.Data;
using JobFinderNet.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System; // Cần cái này để dùng Console
using System.Threading.Tasks;

namespace JobFinderNet.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly ApplicationDbContext _context;

        public ChatHub(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task SendMessageToUser(string receiverUserId, string message)
        {
            var senderUserId = Context.UserIdentifier;

            // 1. In ra để kiểm tra xem ID có đúng không
            Console.WriteLine($"[DEBUG] Đang gửi tin nhắn...");
            Console.WriteLine($"--- Người gửi: {senderUserId}");
            Console.WriteLine($"--- Người nhận: {receiverUserId}");
            Console.WriteLine($"--- Nội dung: {message}");

            try
            {
                // 2. Tạo đối tượng tin nhắn
                var chatMessage = new ChatMessage
                {
                    SenderId = senderUserId,
                    ReceiverId = receiverUserId,
                    Content = message,
                    Timestamp = DateTime.UtcNow
                };

                // 3. Thử lưu vào Database
                _context.ChatMessages.Add(chatMessage);
                await _context.SaveChangesAsync();
                
                Console.WriteLine("[SUCCESS] Đã lưu tin nhắn vào Database thành công!");

                // 4. Chỉ gửi cho người nhận nếu lưu thành công (hoặc gửi luôn tùy logic)
                await Clients.User(receiverUserId).SendAsync("ReceiveMessage", senderUserId, message);
            }
            catch (Exception ex)
            {
                // 5. NẾU LỖI, NÓ SẼ HIỆN Ở ĐÂY
                Console.WriteLine("!!! LỖI NGHIÊM TRỌNG KHI LƯU DB !!!");
                Console.WriteLine($"Lỗi chính: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Lỗi chi tiết (Inner): {ex.InnerException.Message}");
                }
            }
        }
    }
}