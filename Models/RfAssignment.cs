using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RF_Manager.Models
{
    public class RfAssignment
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "RF Unit")]
        public int RfUnitId { get; set; }

        [ForeignKey("RfUnitId")]
        public RfUnit? RfUnit { get; set; }

        [Required]
        [Display(Name = "Motor")]
        public int MotorId { get; set; }

        [ForeignKey("MotorId")]
        public Motor? Motor { get; set; }

        [Required]
        [Display(Name = "Assignment Date")]
        [DataType(DataType.Date)]
        public DateTime AssignmentDate { get; set; }

        [Display(Name = "Returned Date")]
        [DataType(DataType.Date)]
        public DateTime? ReturnedDate { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }
    }
}
