using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using JobFinderNet.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore; // Cần cái này để dùng ToListAsync
using JobFinderNet.Models;

namespace JobFinderNet.Controllers
{
    [Authorize]
    public class ChatController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ChatController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string receiverId)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            // 1. Lấy thông tin người nhận
            var receiver = await _context.Users.FindAsync(receiverId);
            if (receiver == null) return NotFound();

            ViewBag.ReceiverId = receiverId;
            ViewBag.ReceiverName = receiver.UserName; // Hoặc FullName nếu có
            ViewBag.CurrentUserId = currentUserId; // Để View biết tin nhắn nào của mình

            // 2. === ĐÂY LÀ PHẦN QUAN TRỌNG BẠN ĐANG THIẾU ===
            // Lấy danh sách tin nhắn từ Database
            var messages = await _context.ChatMessages
                .Where(m => (m.SenderId == currentUserId && m.ReceiverId == receiverId) ||
                            (m.SenderId == receiverId && m.ReceiverId == currentUserId))
                .OrderBy(m => m.Timestamp) // Sắp xếp theo thời gian
                .ToListAsync();

            // 3. Gửi danh sách tin nhắn sang View
            return View(messages); 
        }
    }
}