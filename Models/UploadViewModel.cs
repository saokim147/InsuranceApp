using Microsoft.AspNetCore.Mvc;

namespace InsuranceWebApp.Models
{
    public class UploadViewModel
    {
        public IFormFile? File { get; set; }
        public bool IsBlackList { get; set; }
        public string Lang { get; set; } = "vi";
    }
}
