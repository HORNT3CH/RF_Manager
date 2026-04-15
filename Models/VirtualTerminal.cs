using System.ComponentModel.DataAnnotations;

namespace RF_Manager.Models
{
    public class VirtualTerminal
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Warehouse")]
        public CompanyLocation Location { get; set; }

        [Required]
        [Display(Name = "Department")]
        [StringLength(100)]
        public string Department { get; set; }

        [Required]
        [Display(Name = "VT Number")]
        [StringLength(50)]
        public string VtNumber { get; set; }

        [Required]
        [Display(Name = "Status")]
        public VirtualTerminalStatus Status { get; set; }

        [Display(Name = "User Assigned")]
        [StringLength(150)]
        public string? UserAssigned { get; set; }

        [Display(Name = "Date Assigned")]
        [DataType(DataType.Date)]
        public DateTime? DateAssigned { get; set; }
    }
}
