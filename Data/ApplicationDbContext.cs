using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using JobFinderNet.Models;

namespace JobFinderNet.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Job> Jobs { get; set; } = null!;
    public DbSet<Application> Applications { get; set; } = null!;
    
    public DbSet<ChatMessage> ChatMessages { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Giữ nguyên các cấu hình của bạn
        builder.Entity<ApplicationUser>().ToTable("users");
        builder.Entity<Job>().ToTable("jobs");
        builder.Entity<Application>().ToTable("applications");

        builder.Entity<Job>()
            .Property(j => j.Title)
            .HasMaxLength(100)
            .IsRequired();

        builder.Entity<Job>()
            .Property(j => j.Description)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Entity<Job>()
            .HasOne(j => j.Employer)
            .WithMany()
            .HasForeignKey(j => j.EmployerId)
            .IsRequired();

        builder.Entity<Application>()
            .HasOne(a => a.Job)
            .WithMany(j => j.Applications) // Giả sử Job có 'ICollection<Application> Applications'
            .HasForeignKey(a => a.JobId)
            .OnDelete(DeleteBehavior.Cascade); // Giữ nguyên Cascade ở đây

        // === SỬA LỖI Ở ĐÂY ===
        builder.Entity<Application>()
            .HasOne(a => a.Applicant)
            .WithMany() // Nếu ApplicationUser có 'ICollection<Application> Applications', hãy thêm 'u => u.Applications' vào đây
            .HasForeignKey(a => a.ApplicantId)
            .OnDelete(DeleteBehavior.NoAction); // <-- ĐỔI TỪ CASCADE SANG NOACTION
        // === CẤU HÌNH CHO CHAT MESSAGE ===
        builder.Entity<ChatMessage>().ToTable("chat_messages"); // Đặt tên bảng

        // Cấu hình mối quan hệ Gửi (Sender)
        builder.Entity<ChatMessage>()
            .HasOne(m => m.Sender)            // Một ChatMessage có MỘT Sender
            .WithMany()                      // Một User có NHIỀU tin nhắn đã gửi (bỏ qua không cần ICollection)
            .HasForeignKey(m => m.SenderId)  // Khóa ngoại là SenderId
            .OnDelete(DeleteBehavior.NoAction); // Khi xóa User, không tự động xóa tin nhắn

        // Cấu hình mối quan hệ Nhận (Receiver)
        builder.Entity<ChatMessage>()
            .HasOne(m => m.Receiver)         // Một ChatMessage có MỘT Receiver
            .WithMany()                      // Một User có NHIỀU tin nhắn đã nhận
            .HasForeignKey(m => m.ReceiverId) // Khóa ngoại là ReceiverId
            .OnDelete(DeleteBehavior.NoAction); // Khi xóa User, không tự động xóa tin nhắn
    }
}
