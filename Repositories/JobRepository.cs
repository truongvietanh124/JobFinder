using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using JobFinderNet.Data;
using JobFinderNet.Models;
using System.Linq;

namespace JobFinderNet.Repositories;

public class JobRepository : IJobRepository
{
    private readonly ApplicationDbContext _context;
    
    public JobRepository(ApplicationDbContext context)
    {
        _context = context;
    }
    
    public async Task<bool> ApplyForJobAsync(int jobId, string userId)
    {
        var job = await _context.Jobs.FindAsync(jobId);
        var applicant = await _context.Users.FindAsync(userId) as ApplicationUser;
        
        if (job == null || applicant == null) return false;
        
        var existingApplication = await _context.Applications
            .FirstOrDefaultAsync(a => a.JobId == jobId && a.ApplicantId == userId);
        
        if (existingApplication != null) return false;
        
        var application = new Application
        {
            JobId = jobId,
            Job = job,
            ApplicantId = userId,
            Applicant = applicant,
            Status = ApplicationStatus.Pending,
            AppliedDate = DateTime.UtcNow
        };

        _context.Applications.Add(application);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<Job?> GetByIdAsync(int id)
    {
        return await _context.Jobs
            .Include(j => j.Employer)
            .Include(j => j.Applications)
            .FirstOrDefaultAsync(j => j.Id == id);
    }

    public async Task<List<Job>> GetActiveJobsAsync()
    {
        return await _context.Jobs
            .Include(j => j.Employer)
            .Where(j => j.IsActive)
            .OrderByDescending(j => j.PostedDate)
            .ToListAsync();
    }

    public async Task<List<Job>> GetEmployerJobsAsync(string employerId)
    {
        return await _context.Jobs
            .Include(j => j.Applications)
            .Where(j => j.EmployerId == employerId)
            .OrderByDescending(j => j.PostedDate)
            .ToListAsync();
    }

    public async Task CreateJobAsync(Job job)
    {
        job.PostedDate = DateTime.UtcNow;
        job.IsActive = true;
        await _context.Jobs.AddAsync(job);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateJobAsync(Job job)
    {
        var existingJob = await _context.Jobs.FindAsync(job.Id);
        if (existingJob != null)
        {
            existingJob.Title = job.Title;
            existingJob.Description = job.Description;
            existingJob.CompanyName = job.CompanyName;
            existingJob.IsActive = job.IsActive;
            existingJob.Location = job.Location;
            existingJob.Salary = job.Salary;
            existingJob.ExperienceRequired = job.ExperienceRequired;
            existingJob.JobType = job.JobType;
            
            // Cập nhật Logo nếu có
            if (!string.IsNullOrEmpty(job.CompanyLogoUrl))
            {
                existingJob.CompanyLogoUrl = job.CompanyLogoUrl;
            }

            await _context.SaveChangesAsync();
        }
    }

    public async Task ToggleJobStatusAsync(int id)
    {
        var job = await _context.Jobs.FindAsync(id);
        if (job != null)
        {
            job.IsActive = !job.IsActive;
            await _context.SaveChangesAsync();
        }
    }

    public async Task<bool> JobExists(int id)
    {
        return await _context.Jobs.AnyAsync(j => j.Id == id);
    }

    public async Task<PaginatedList<Job>> GetPaginatedJobsAsync(int pageIndex, int pageSize)
    {
        var query = _context.Jobs
            .Include(j => j.Employer)
            .Where(j => j.IsActive)
            .OrderByDescending(j => j.PostedDate);
            
        var count = await query.CountAsync();
        var items = await query.Skip((pageIndex - 1) * pageSize)
                              .Take(pageSize)
                              .ToListAsync();
                              
        return new PaginatedList<Job>(items, count, pageIndex, pageSize);
    }

    public async Task<List<Job>> SearchJobsAsync(string query)
    {
        return await _context.Jobs
            .Include(j => j.Employer)
            .Where(j => j.IsActive && 
                (j.Title.Contains(query) || 
                 j.Description.Contains(query) || 
                 j.CompanyName.Contains(query)))
            .OrderByDescending(j => j.PostedDate)
            .ToListAsync();
    }

    public async Task<List<Job>> GetRecentJobsAsync(int count)
    {
        return await _context.Jobs
            .Include(j => j.Employer)
            .Where(j => j.IsActive)
            .OrderByDescending(j => j.PostedDate)
            .Take(count)
            .ToListAsync();
    }

    public async Task DeleteJobAsync(int id)
    {
        var job = await _context.Jobs.FindAsync(id);
        if (job != null)
        {
            _context.Jobs.Remove(job);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<IEnumerable<Job>> GetByCompanyAsync(string company)
    {
        return await _context.Jobs
            .Where(job => job.CompanyName == company)
            .ToListAsync();
    }

    // === ĐÂY LÀ HÀM ĐƯỢC GỌI Ở TRANG INDEX ===
    public async Task<IEnumerable<Job>> GetActiveJobsAsync(int page, int pageSize)
    {
        return await _context.Jobs
            .Where(j => j.IsActive)
            .OrderByDescending(j => j.PostedDate) // <--- Đã sửa thành Descending (Mới nhất lên đầu)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<int> GetTotalActiveJobsCount()
    {
        return await _context.Jobs
            .Where(j => j.IsActive)
            .CountAsync();
    }
    public async Task<PaginatedList<Job>> FindJobsAsync(string? keyword, string? jobType, string? location, int? minSalary, int pageIndex, int pageSize)
    {
        // 1. Khởi tạo Query (chưa chạy lệnh SQL)
        var query = _context.Jobs
            .Include(j => j.Employer)
            .Where(j => j.IsActive)
            .AsQueryable(); // Chuyển sang IQueryable để cộng dồn điều kiện

        // 2. Cộng dồn các điều kiện lọc (Nếu người dùng có nhập)
    
        // Lọc theo từ khóa (Title hoặc Description)
        if (!string.IsNullOrEmpty(keyword))
        {
            query = query.Where(j => j.Title.Contains(keyword) || 
                                     j.Description.Contains(keyword) ||
                                     j.CompanyName.Contains(keyword));
        }

        // Lọc theo loại công việc
        if (!string.IsNullOrEmpty(jobType))
        {
            query = query.Where(j => j.JobType == jobType);
        }

        // Lọc theo địa điểm
        if (!string.IsNullOrEmpty(location))
        {
            query = query.Where(j => j.Location.Contains(location));
        }

        // Lọc theo lương (Logic này tùy thuộc vào cách bạn lưu lương là string hay number)
        // Giả sử bạn lưu lương dạng text "$1000", phần này sẽ khó lọc chính xác.
        // Tạm thời chúng ta bỏ qua lọc lương nếu DB chưa chuẩn hóa số.
    
        // 3. Sắp xếp: Mới nhất lên đầu
        query = query.OrderByDescending(j => j.PostedDate);

        // 4. Phân trang
        var count = await query.CountAsync();
        var items = await query.Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PaginatedList<Job>(items, count, pageIndex, pageSize);
    }
}