using System.ComponentModel.DataAnnotations;
using RF_Manager.Models;

namespace RF_Manager.ViewModels
{
    public class RfHoldingReturnToActiveViewModel
    {
        [Required]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Warehouse")]
        public CompanyLocation Location { get; set; }

        [Required]
        [Display(Name = "Serial Number")]
        public string SerialNumber { get; set; }

        [Display(Name = "Screen Size")]
        public string? ScreenSize { get; set; }

        [Required]
        [Display(Name = "RF Number")]
        [StringLength(50)]
        public string RfNumber { get; set; }

        [Display(Name = "IP Address")]
        [StringLength(50)]
        public string? IpAddress { get; set; }

        [Display(Name = "Comments / Notes")]
        [StringLength(1000)]
        public string? Notes { get; set; }
    }
}