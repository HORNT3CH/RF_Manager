using Microsoft.AspNetCore.Mvc.Rendering;
using RF_Manager.Models;

namespace RF_Manager.ViewModels
{
    public class RfAssignmentsDashboardViewModel
    {
        public CompanyLocation SelectedLocation { get; set; }

        public List<SelectListItem> LocationOptions { get; set; } = new();

        public int ActiveRfCount { get; set; }
        public int StorageRfCount { get; set; }
        public int OutOfServiceRfCount { get; set; }
        public int OutForRepairRfCount { get; set; }
        public int CurrentlyAssignedRfCount { get; set; }

        public List<RfAssignment> OpenAssignments { get; set; } = new();
        public List<RfUnit> OutOfServiceUnits { get; set; } = new();
        public List<RfUnit> OutForRepairUnits { get; set; } = new();
        public List<RfUnit> StorageUnits { get; set; } = new();
        public List<RfUnit> AvailableUnits { get; set; } = new();
    }
}