using System.Security.Claims; // <--- DÒNG BẠN CẦN THÊM
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using JobFinderNet.Repositories;
using JobFinderNet.Models;
using JobFinderNet.Models.ViewModels;
using Microsoft.Extensions.Logging;

namespace JobFinderNet.Controllers;

[Authorize(Roles = "Employer,Admin")]
public class JobsController : Controller
{
    private readonly IJobRepository _jobRepository;
    private readonly IApplicationRepository _applicationRepository;
    private readonly ILogger<JobsController> _logger;
    
    public JobsController(
        IJobRepository jobRepository,
        IApplicationRepository applicationRepository,
        ILogger<JobsController> logger)
    {
        _jobRepository = jobRepository;
        _applicationRepository = applicationRepository;
        _logger = logger;
    }

    // [Hàm Index() cũ - Tôi đã xóa để thay bằng hàm Index(filter) bên dưới]
    // ...

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        _logger.LogInformation("Fetching job details for ID: {Id}", id);
        
        var job = await _jobRepository.GetByIdAsync(id);
        
        _logger.LogInformation("Job found: {JobFound}", job != null);
        
        if (job == null)
        {
            _logger.LogWarning("Job not found for ID: {Id}", id);
            return NotFound();
        }

        // Lấy danh sách Applications (Để hiển thị nút Chat cho Employer)
        var applications = await _applicationRepository.GetJobApplications(id);
        job.Applications = applications.ToList();
        
        return View(job);
    }

    [Authorize(Roles = "Employer")]
    public IActionResult Create()
    {
        return View();
    }

    // === HÀM CREATE CÓ UPLOAD LOGO & DEBUG LOG ===
    [HttpPost]
    [Authorize(Roles = "Employer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Job job, IFormFile? logoFile)
    {
        // ... (Debug logs) ...

        ModelState.Remove("Employer");
        ModelState.Remove("EmployerId");
        ModelState.Remove("CompanyLogoUrl");
        ModelState.Remove("Applications"); 

        if (ModelState.IsValid)
        {
            job.EmployerId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? 
                throw new InvalidOperationException("User ID not found");

            if (logoFile != null && logoFile.Length > 0)
            {
                // === BỎ COMMENT ĐOẠN NÀY ===
                try 
                {
                    Console.WriteLine("[DEBUG] Starting File Upload Process...");

                    var fileName = Path.GetFileName(logoFile.FileName);
                    // DÒNG NÀY ĐỊNH NGHĨA BIẾN BẠN BỊ LỖI
                    var uniqueFileName = Guid.NewGuid().ToString() + "_" + fileName; 
                    
                    var uploadFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "jobs");
                    
                    if (!Directory.Exists(uploadFolder)) 
                    {
                        Directory.CreateDirectory(uploadFolder);
                        Console.WriteLine($"[DEBUG] Created directory: {uploadFolder}");
                    }

                    var filePath = Path.Combine(uploadFolder, uniqueFileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await logoFile.CopyToAsync(stream);
                    }

                    // Dòng này bây giờ sẽ chạy đúng
                    job.CompanyLogoUrl = "/images/jobs/" + uniqueFileName; 
                    
                    Console.WriteLine($"[DEBUG] File saved successfully at: {filePath}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[ERROR] File upload failed: {ex.Message}");
                }
                // ============================
            }
            
            await _jobRepository.CreateJobAsync(job);
            Console.WriteLine("[DEBUG] Job saved to Database.");
            return RedirectToAction(nameof(Index));
        }

        // ... (Debug lỗi ModelState) ...

        return View(job);
    }

    public async Task<IActionResult> Applications(int jobId)
    {
        return View(await _applicationRepository.GetJobApplications(jobId));
    }

    [AllowAnonymous]
    public async Task<IActionResult> Search(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return RedirectToAction(nameof(Index));
        
        var jobs = await _jobRepository.SearchJobsAsync(query);
        return View("Index", jobs); // <-- Lỗi tiềm ẩn: View "Index" mong đợi JobSearchViewModel
    }

    [AllowAnonymous]
    public async Task<IActionResult> Jobs()
    {
        int page = 1; 
        int pageSize = 10; 
        var jobs = await _jobRepository.GetActiveJobsAsync(page, pageSize);
        return View(jobs); // <-- Lỗi tiềm ẩn: View "Jobs" mong đợi JobSearchViewModel
    }

    [AllowAnonymous]
    public async Task<IActionResult> LoadMoreJobs(int page = 1)
    {
        int pageSize = 10;
        var jobs = await _jobRepository.GetActiveJobsAsync(page, pageSize);
        var totalJobs = await _jobRepository.GetTotalActiveJobsCount();
        var totalPages = (int)Math.Ceiling((double)totalJobs / pageSize);
        
        return Json(new { 
            jobs,
            currentPage = page,
            totalPages
        });
    }

    // === HÀM INDEX MỚI CÓ BỘ LỌC ===
    [AllowAnonymous]
    public async Task<IActionResult> Index(string? keyword, string? jobType, string? location, int page = 1)
    {
        int pageSize = 10;
        var result = await _jobRepository.FindJobsAsync(keyword, jobType, location, null, page, pageSize);

        var viewModel = new JobSearchViewModel
        {
            // Gán danh sách job (chính là "result" vì nó kế thừa List)
            Jobs = result, 
    
            // Gán các thông tin phân trang
            TotalPages = result.TotalPages,
            CurrentPage = page,
    
            // Giữ lại giá trị lọc
            Keyword = keyword,
            JobType = jobType,
            Location = location
        };

        return View(viewModel);
    }
}