using System.Collections.Generic;

namespace JobFinderNet.Models.ViewModels
{
    public class JobSearchViewModel
    {
        // Dữ liệu đầu vào (người dùng chọn)
        public string? Keyword { get; set; }
        public string? JobType { get; set; }
        public string? Location { get; set; }
        public int? MinSalary { get; set; }
        
        // Dữ liệu phân trang
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; }

        // Kết quả trả về
        public IEnumerable<Job> Jobs { get; set; } = new List<Job>();
    }
}