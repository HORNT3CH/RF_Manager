using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RF_Manager.Data;
using RF_Manager.Models;
using RF_Manager.ViewModels;

namespace RF_Manager.Controllers
{
    public class MotorsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MotorsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Motors
        public async Task<IActionResult> Index(CompanyLocation selectedLocation = CompanyLocation.Hesperia)
        {
            var vm = new MotorIndexViewModel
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

                Motors = await _context.Motors
                    .Where(m => m.Location == selectedLocation)
                    .OrderBy(m => m.MotorId)
                    .ToListAsync()
            };

            return View(vm);
        }

        // GET: Motors/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var motor = await _context.Motors
                .FirstOrDefaultAsync(m => m.Id == id);

            if (motor == null)
            {
                return NotFound();
            }

            return View(motor);
        }

        // GET: Motors/Create
        public IActionResult Create()
        {
            var model = new Motor
            {
                Location = CompanyLocation.Hesperia
            };

            return View(model);
        }

        // POST: Motors/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,MotorId,Make,Model,SerialNumber,EquipmentType,Location,Department")] Motor motor)
        {
            if (ModelState.IsValid)
            {
                _context.Add(motor);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index), new { selectedLocation = motor.Location });
            }

            return View(motor);
        }

        // GET: Motors/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var motor = await _context.Motors.FindAsync(id);
            if (motor == null)
            {
                return NotFound();
            }

            return View(motor);
        }

        // POST: Motors/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,MotorId,Make,Model,SerialNumber,EquipmentType,Location,Department")] Motor motor)
        {
            if (id != motor.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(motor);
            }

            try
            {
                _context.Update(motor);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!MotorExists(motor.Id))
                {
                    return NotFound();
                }

                throw;
            }

            return RedirectToAction(nameof(Index), new { selectedLocation = motor.Location });
        }

        // GET: Motors/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var motor = await _context.Motors
                .FirstOrDefaultAsync(m => m.Id == id);

            if (motor == null)
            {
                return NotFound();
            }

            return View(motor);
        }

        // POST: Motors/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var motor = await _context.Motors.FindAsync(id);
            if (motor != null)
            {
                var location = motor.Location;

                var hasAssignments = await _context.RfAssignments
                    .AnyAsync(a => a.MotorId == id);

                if (hasAssignments)
                {
                    TempData["ErrorMessage"] = "Cannot delete a Motor that has assignment history.";
                    return RedirectToAction(nameof(Index), new { selectedLocation = location });
                }

                _context.Motors.Remove(motor);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index), new { selectedLocation = location });
            }

            return RedirectToAction(nameof(Index));
        }

        private bool MotorExists(int id)
        {
            return _context.Motors.Any(e => e.Id == id);
        }
    }
}