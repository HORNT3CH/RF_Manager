using System.ComponentModel.DataAnnotations;
using static RF_Manager.Models.Enums;

namespace RF_Manager.Models
{
    public class Motor
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Motor ID")]
        [StringLength(50)]
        public string MotorId { get; set; }

        [StringLength(100)]
        public string? Make { get; set; }

        [StringLength(100)]
        public string? Model { get; set; }

        [Display(Name = "Serial Number")]
        [StringLength(100)]
        public string? SerialNumber { get; set; }

        [Required]
        [Display(Name = "Equipment Type")]
        public EquipmentType EquipmentType { get; set; }

        [Required]
        [Display(Name = "Warehouse")]
        public CompanyLocation Location { get; set; }

        [Display(Name = "Department")]
        [StringLength(100)]
        public string? Department { get; set; }

        public ICollection<RfAssignment>? RfAssignments { get; set; }
    }
}