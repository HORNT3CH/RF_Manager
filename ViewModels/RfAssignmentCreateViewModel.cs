using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace RF_Manager.ViewModels
{
    public class RfAssignmentCreateViewModel
    {
        [Required]
        [Display(Name = "RF Unit")]
        public int RfUnitId { get; set; }

        [Required]
        [Display(Name = "Motor")]
        public int MotorId { get; set; }

        [Required]
        [Display(Name = "Assignment Date")]
        [DataType(DataType.Date)]
        public DateTime AssignmentDate { get; set; } = DateTime.Today;

        public string? Notes { get; set; }

        public List<SelectListItem>? RfUnits { get; set; }
        public List<SelectListItem>? Motors { get; set; }
    }
}
