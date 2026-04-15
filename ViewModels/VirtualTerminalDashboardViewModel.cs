using Microsoft.AspNetCore.Mvc.Rendering;
using RF_Manager.Models;

namespace RF_Manager.ViewModels
{
    public class VirtualTerminalDashboardViewModel
    {
        public CompanyLocation SelectedLocation { get; set; }

        public List<SelectListItem> LocationOptions { get; set; } = new();

        public int ActiveCount { get; set; }
        public int NonActiveCount { get; set; }
        public int AssignedCount { get; set; }

        public List<VirtualTerminal> VirtualTerminals { get; set; } = new();
    }
}
