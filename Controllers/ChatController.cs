using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using JobFinderNet.Data;
using System.Security.Claims;

namespace JobFinderNet.Controllers
{
    [Authorize] // Yêu cầu người dùng phải đăng nhập
    public class ChatController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ChatController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Action này sẽ mở trang chat
        // Nó nhận ID của người mà bạn muốn chat cùng (receiverId)
        public async Task<IActionResult> Index(string receiverId)
        {
            // Lấy thông tin người nhận để hiển thị tên (nếu muốn)
            var receiver = await _context.Users.FindAsync(receiverId);
            if (receiver == null)
            {
                return NotFound("Người dùng không tồn tại");
            }

            // Gửi ID và Tên của người nhận sang View
            ViewBag.ReceiverId = receiverId;
            ViewBag.ReceiverName = receiver.UserName; // Hoặc Email, FullName...

            // Lấy ID của người dùng hiện tại (người gửi)
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // Tải lịch sử tin nhắn (NÂNG CAO, có thể làm sau)
            // var messages = await _context.ChatMessages
            //     .Where(m => (m.SenderId == currentUserId && m.ReceiverId == receiverId) ||
            //                   (m.SenderId == receiverId && m.ReceiverId == currentUserId))
            //     .OrderBy(m => m.Timestamp)
            //     .ToListAsync();
            
            // return View(messages);

            return View(); // Tạm thời chỉ trả về View rỗng
        }
    }
}