using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RF_Manager.Data;
using RF_Manager.Models;
using RF_Manager.ViewModels;
using static RF_Manager.Models.Enums;

namespace RF_Manager.Controllers
{
    public class RfUnitsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RfUnitsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(CompanyLocation selectedLocation = CompanyLocation.Hesperia)
        {
            var vm = new RfUnitIndexViewModel
            {
                SelectedLocation = selectedLocation,
                LocationOptions = Enum.GetValues(typeof(CompanyLocation))
                    .Cast<CompanyLocation>()
                    .Select(l => new SelectListItem
                    {
                        Value = l.ToString(),
                        Text = l.ToString(),
                        Selected = l == selectedLocation
                    })
                    .ToList(),

                RfUnits = await _context.RfUnits
                    .Where(r => r.Location == selectedLocation)
                    .OrderBy(r => r.RfNumber)
                    .ToListAsync()
            };

            return View(vm);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var rfUnit = await _context.RfUnits
                .FirstOrDefaultAsync(m => m.Id == id);

            if (rfUnit == null)
            {
                return NotFound();
            }

            return View(rfUnit);
        }

        public IActionResult Create()
        {
            var model = new RfUnit
            {
                Status = RfUnitStatus.Active,
                IsAssigned = false,
                Location = CompanyLocation.Hesperia
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,RfNumber,IpAddress,SerialNumber,Status,Location,ScreenSize,Comments")] RfUnit rfUnit)
        {
            if (ModelState.IsValid)
            {
                rfUnit.IsAssigned = false;

                _context.Add(rfUnit);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            return View(rfUnit);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var rfUnit = await _context.RfUnits.FindAsync(id);
            if (rfUnit == null)
            {
                return NotFound();
            }

            return View(rfUnit);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,RfNumber,IpAddress,SerialNumber,Status,Location,ScreenSize,Comments,IsAssigned")] RfUnit rfUnit)
        {
            if (id != rfUnit.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(rfUnit);
            }

            try
            {
                var hasOpenAssignment = await _context.RfAssignments
                    .AnyAsync(a => a.RfUnitId == rfUnit.Id && a.ReturnedDate == null);

                if (rfUnit.Status == RfUnitStatus.OutForRepair
                    || rfUnit.Status == RfUnitStatus.Storage
                    || rfUnit.Status == RfUnitStatus.OutOfService)
                {
                    rfUnit.IsAssigned = false;
                }
                else
                {
                    rfUnit.IsAssigned = hasOpenAssignment;
                }

                _context.Update(rfUnit);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.RfUnits.Any(e => e.Id == rfUnit.Id))
                {
                    return NotFound();
                }

                throw;
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var rfUnit = await _context.RfUnits
                .FirstOrDefaultAsync(m => m.Id == id);

            if (rfUnit == null)
            {
                return NotFound();
            }

            return View(rfUnit);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var rfUnit = await _context.RfUnits.FindAsync(id);

            if (rfUnit != null)
            {
                var location = rfUnit.Location;

                // Delete all assignment history tied to this RF Unit
                var assignments = await _context.RfAssignments
                    .Where(a => a.RfUnitId == id)
                    .ToListAsync();

                if (assignments.Any())
                {
                    _context.RfAssignments.RemoveRange(assignments);
                }

                _context.RfUnits.Remove(rfUnit);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index), new { selectedLocation = location });
            }

            return RedirectToAction(nameof(Index));
        }
    }
}