using System.ComponentModel.DataAnnotations;

namespace RF_Manager.Models
{
    public class RfDeviceHolding
    {
        public int Id { get; set; }

        public int? RfUnitId { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Serial Number")]
        public string SerialNumber { get; set; }

        [StringLength(50)]
        [Display(Name = "IP Address")]
        public string? IpAddress { get; set; }

        [Required]
        [Display(Name = "Warehouse")]
        public CompanyLocation Location { get; set; }

        [StringLength(50)]
        [Display(Name = "Screen Size")]
        public string? ScreenSize { get; set; }

        [Required]
        [Display(Name = "Holding Status")]
        public RfHoldingStatus HoldingStatus { get; set; }

        [Required]
        [Display(Name = "Date Entered")]
        public DateTime DateEntered { get; set; } = DateTime.Now;

        [Display(Name = "Date Resolved")]
        public DateTime? DateResolved { get; set; }

        [StringLength(150)]
        public string? Vendor { get; set; }

        [StringLength(1000)]
        public string? Notes { get; set; }
    }
}