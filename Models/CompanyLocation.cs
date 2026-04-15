using System.ComponentModel.DataAnnotations;

namespace RF_Manager.Models
{
    public enum CompanyLocation
    {
        [Display(Name = "Hesperia")]
        Hesperia = 0,

        [Display(Name = "Hudson")]
        Hudson = 1,

        [Display(Name = "Poland")]
        Poland = 2,
    }
}