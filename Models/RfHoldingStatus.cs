using System.ComponentModel.DataAnnotations;

namespace RF_Manager.Models
{
    public enum RfHoldingStatus
    {
        [Display(Name = "Not Configured")]
        NotConfigured = 0,

        [Display(Name = "Out For Repair")]
        OutForRepair = 1,

        [Display(Name = "Fixed In House")]
        FixedInHouse = 2,

        [Display(Name = "Ready To Configure")]
        ReadyToConfigure = 3,

        [Display(Name = "Ready To Deploy")]
        ReadyToDeploy = 4,

        [Display(Name = "Scrapped")]
        Scrapped = 5
    }
}