using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using JobFinderNet.Services;
using JobFinderNet.Repositories;
using JobFinderNet.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using JobFinderNet.Data;

namespace JobFinderNet.Controllers;

[Authorize]
public class ApplicationsController : Controller
{
    private readonly JobService _jobService;
    private readonly IApplicationRepository _repository;
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ApplicationsController(
        JobService jobService,
        IApplicationRepository repository,
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _jobService = jobService;
        _repository = repository;
        _context = context;
        _userManager = userManager;
    }

    // --- ỨNG VIÊN NỘP ĐƠN ---
    [HttpPost]
    [Authorize(Roles = "Applicant")]
    public async Task<IActionResult> Apply(int jobId)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return NotFound();
        }

        var job = await _context.Jobs.FindAsync(jobId);
        if (job == null || !job.IsActive)
        {
            return NotFound();
        }

        // Check if user already applied
        var existingApplication = await _context.Applications
            .FirstOrDefaultAsync(a => a.JobId == jobId && a.ApplicantId == user.Id);
        
        if (existingApplication != null)
        {
            TempData["Error"] = "You have already applied for this job.";
            return RedirectToAction("Details", "Jobs", new { id = jobId });
        }

        var application = new Application
        {
            JobId = jobId,
            Job = job,
            ApplicantId = user.Id,
            Applicant = user,
            Status = ApplicationStatus.Pending, // Trạng thái ban đầu
            AppliedDate = DateTime.UtcNow
        };

        _context.Applications.Add(application);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Your application has been submitted successfully!";
        return RedirectToAction("Details", "Jobs", new { id = jobId });
    }

    // --- XEM DANH SÁCH ĐƠN ĐÃ NỘP ---
    [HttpGet]
    public async Task<IActionResult> MyApplications()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var applications = await _context.Applications
            .Include(a => a.Job)
            .Where(a => a.ApplicantId == user.Id)
            .OrderByDescending(a => a.AppliedDate)
            .ToListAsync();

        return View(applications);
    }

    // === [MỚI] NHÀ TUYỂN DỤNG CHẤP NHẬN HỒ SƠ ===
    [HttpPost]
    [Authorize(Roles = "Employer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int id)
    {
        // 1. Tìm đơn ứng tuyển kèm thông tin Job
        var application = await _context.Applications
            .Include(a => a.Job)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (application == null) return NotFound();

        // 2. Bảo mật: Kiểm tra xem Employer hiện tại có phải chủ Job này không
        var currentUser = await _userManager.GetUserAsync(User);
        if (application.Job.EmployerId != currentUser.Id)
        {
            return Forbid(); // Không được sửa đơn của Job người khác
        }

        // 3. Cập nhật trạng thái
        application.Status = ApplicationStatus.Accepted;
        
        await _context.SaveChangesAsync();
        
        TempData["Success"] = "Đã chấp nhận hồ sơ ứng viên!";
        return RedirectToAction("Details", "Jobs", new { id = application.JobId });
    }

    // === [MỚI] NHÀ TUYỂN DỤNG TỪ CHỐI HỒ SƠ ===
    [HttpPost]
    [Authorize(Roles = "Employer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var application = await _context.Applications
            .Include(a => a.Job)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (application == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (application.Job.EmployerId != currentUser.Id)
        {
            return Forbid();
        }

        // Cập nhật trạng thái
        application.Status = ApplicationStatus.Rejected;

        await _context.SaveChangesAsync();

        TempData["Success"] = "Đã từ chối hồ sơ ứng viên.";
        return RedirectToAction("Details", "Jobs", new { id = application.JobId });
    }
}