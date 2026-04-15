using System.ComponentModel.DataAnnotations;

namespace RF_Manager.Models
{
    public enum VirtualTerminalStatus
    {
        [Display(Name = "Active")]
        Active = 0,

        [Display(Name = "Non-Active")]
        NonActive = 1
    }
}
