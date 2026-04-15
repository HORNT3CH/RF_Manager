using System.ComponentModel.DataAnnotations;
using static RF_Manager.Models.Enums;

namespace RF_Manager.Models
{
    public class RfUnit
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "RF Number")]
        [StringLength(50)]
        public string? RfNumber { get; set; }

        [Display(Name = "IP Address")]
        [StringLength(50)]
        public string? IpAddress { get; set; }

        [Display(Name = "Serial Number")]
        [StringLength(100)]
        public string? SerialNumber { get; set; }

        [Required]
        [Display(Name = "Status")]
        public RfUnitStatus Status { get; set; }

        [Required]
        [Display(Name = "Equipment Type")]
        public EquipmentType EquipmentType { get; set; }

        [Required]
        [Display(Name = "Location")]
        public CompanyLocation Location { get; set; }

        [Display(Name = "Department")]
        [StringLength(100)]
        public string? Department { get; set; }

        [Display(Name = "Screen Size")]
        [StringLength(50)]
        public string? ScreenSize { get; set; }

        [StringLength(500)]
        public string? Comments { get; set; }

        [Display(Name = "Currently Assigned")]
        public bool IsAssigned { get; set; }

        public ICollection<RfAssignment>? RfAssignments { get; set; }
    }
}