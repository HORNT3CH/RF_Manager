using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RF_Manager.Data;
using RF_Manager.Models;
using RF_Manager.ViewModels;

namespace RF_Manager.Controllers
{
    public class VirtualTerminalsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VirtualTerminalsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: VirtualTerminals
        public async Task<IActionResult> Index(CompanyLocation selectedLocation = CompanyLocation.Hesperia)
        {
            var vts = await _context.VirtualTerminals
                .Where(v => v.Location == selectedLocation)
                .OrderBy(v => v.Department)
                .ThenBy(v => v.VtNumber)
                .ToListAsync();

            var vm = new VirtualTerminalDashboardViewModel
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

                ActiveCount = vts.Count(v => v.Status == VirtualTerminalStatus.Active),
                NonActiveCount = vts.Count(v => v.Status == VirtualTerminalStatus.NonActive),
                AssignedCount = vts.Count(v => !string.IsNullOrWhiteSpace(v.UserAssigned)),
                VirtualTerminals = vts
            };

            return View(vm);
        }

        // GET: VirtualTerminals/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var vt = await _context.VirtualTerminals
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vt == null)
            {
                return NotFound();
            }

            return View(vt);
        }

        // GET: VirtualTerminals/Create
        public IActionResult Create()
        {
            var model = new VirtualTerminal
            {
                Location = CompanyLocation.Hesperia,
                Status = VirtualTerminalStatus.Active,
                DateAssigned = DateTime.Today
            };

            return View(model);
        }

        // POST: VirtualTerminals/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Location,Department,VtNumber,Status,UserAssigned,DateAssigned")] VirtualTerminal vt)
        {
            if (ModelState.IsValid)
            {
                if (string.IsNullOrWhiteSpace(vt.UserAssigned))
                {
                    vt.DateAssigned = null;
                }

                _context.Add(vt);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index), new { selectedLocation = vt.Location });
            }

            return View(vt);
        }

        // GET: VirtualTerminals/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var vt = await _context.VirtualTerminals.FindAsync(id);
            if (vt == null)
            {
                return NotFound();
            }

            return View(vt);
        }

        // POST: VirtualTerminals/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Location,Department,VtNumber,Status,UserAssigned,DateAssigned")] VirtualTerminal vt)
        {
            if (id != vt.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(vt);
            }

            try
            {
                if (string.IsNullOrWhiteSpace(vt.UserAssigned))
                {
                    vt.DateAssigned = null;
                }

                _context.Update(vt);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.VirtualTerminals.Any(e => e.Id == vt.Id))
                {
                    return NotFound();
                }

                throw;
            }

            return RedirectToAction(nameof(Index), new { selectedLocation = vt.Location });
        }

        // GET: VirtualTerminals/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var vt = await _context.VirtualTerminals
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vt == null)
            {
                return NotFound();
            }

            return View(vt);
        }

        // POST: VirtualTerminals/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var vt = await _context.VirtualTerminals.FindAsync(id);

            if (vt != null)
            {
                var location = vt.Location;

                _context.VirtualTerminals.Remove(vt);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index), new { selectedLocation = location });
            }

            return RedirectToAction(nameof(Index));
        }
    }
}