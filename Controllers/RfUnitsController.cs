using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RF_Manager.Models;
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

        // GET: RfUnits
        public async Task<IActionResult> Index()
        {
            var rfUnits = await _context.RfUnits
                .OrderBy(r => r.RfNumber)
                .ToListAsync();

            return View(rfUnits);
        }

        // GET: RfUnits/Details/5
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

        // GET: RfUnits/Create
        public IActionResult Create()
        {
            var model = new RfUnit
            {
                Status = RfUnitStatus.Active,
                IsAssigned = false
            };

            return View(model);
        }

        // POST: RfUnits/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,RfNumber,IpAddress,SerialNumber,Status,EquipmentType,ScreenSize,Comments")] RfUnit rfUnit)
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

        // GET: RfUnits/Edit/5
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

        // POST: RfUnits/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,RfNumber,IpAddress,SerialNumber,Status,EquipmentType,ScreenSize,Comments,IsAssigned")] RfUnit rfUnit)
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

                if (rfUnit.Status == RfUnitStatus.OutForRepair || rfUnit.Status == RfUnitStatus.Storage)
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
                if (!RfUnitExists(rfUnit.Id))
                {
                    return NotFound();
                }

                throw;
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: RfUnits/Delete/5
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

        // POST: RfUnits/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var rfUnit = await _context.RfUnits.FindAsync(id);
            if (rfUnit != null)
            {
                var hasOpenAssignment = await _context.RfAssignments
                    .AnyAsync(a => a.RfUnitId == id && a.ReturnedDate == null);

                if (hasOpenAssignment)
                {
                    TempData["ErrorMessage"] = "Cannot delete an RF Unit that has an open assignment.";
                    return RedirectToAction(nameof(Index));
                }

                _context.RfUnits.Remove(rfUnit);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private bool RfUnitExists(int id)
        {
            return _context.RfUnits.Any(e => e.Id == id);
        }
    }
}
