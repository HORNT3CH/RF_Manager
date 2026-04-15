using Microsoft.AspNetCore.Mvc.Rendering;
using RF_Manager.Models;

namespace RF_Manager.ViewModels
{
    public class RfUnitIndexViewModel
    {
        public CompanyLocation SelectedLocation { get; set; }

        public List<SelectListItem> LocationOptions { get; set; } = new();

        public List<RfUnit> RfUnits { get; set; } = new();
    }
}