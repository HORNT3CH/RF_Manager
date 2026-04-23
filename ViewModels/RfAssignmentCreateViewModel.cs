using Microsoft.AspNetCore.Mvc.Rendering;
using RF_Manager.Models;
using System.ComponentModel.DataAnnotations;

namespace RF_Manager.ViewModels
{
    public class RfAssignmentCreateViewModel
    {
        [Required]
        [Display(Name = "Warehouse")]
        public CompanyLocation SelectedLocation { get; set; } = CompanyLocation.Hesperia;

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

        public List<SelectListItem> LocationOptions { get; set; } = new();
        public List<SelectListItem> RfUnits { get; set; } = new();
        public List<SelectListItem> Motors { get; set; } = new();
    }
}