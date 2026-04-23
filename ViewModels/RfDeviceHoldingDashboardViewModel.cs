using Microsoft.AspNetCore.Mvc.Rendering;
using RF_Manager.Models;

namespace RF_Manager.ViewModels
{
    public class RfDeviceHoldingDashboardViewModel
    {
        public CompanyLocation SelectedLocation { get; set; }

        public List<SelectListItem> LocationOptions { get; set; } = new();

        public int NotConfiguredCount { get; set; }
        public int OutForRepairCount { get; set; }
        public int FixedInHouseCount { get; set; }
        public int ReadyToConfigureCount { get; set; }
        public int ReadyToDeployCount { get; set; }

        public List<RfDeviceHolding> Items { get; set; } = new();
    }
}