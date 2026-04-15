using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RF_Manager.Data;
using RF_Manager.Models;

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
        public async Task<IActionResult> Index()
        {
            var motors = await _context.Motors
                .OrderBy(m => m.MotorId)
                .ToListAsync();

            return View(motors);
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
            return View();
        }

        // POST: Motors/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,MotorId,Make,Model,SerialNumber,EquipmentType")] Motor motor)
        {
            if (ModelState.IsValid)
            {
                _context.Add(motor);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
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
        public async Task<IActionResult> Edit(int id, [Bind("Id,MotorId,Make,Model,SerialNumber,EquipmentType")] Motor motor)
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

            return RedirectToAction(nameof(Index));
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
                var hasAssignments = await _context.RfAssignments
                    .AnyAsync(a => a.MotorId == id);

                if (hasAssignments)
                {
                    TempData["ErrorMessage"] = "Cannot delete a Motor that has assignment history.";
                    return RedirectToAction(nameof(Index));
                }

                _context.Motors.Remove(motor);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private bool MotorExists(int id)
        {
            return _context.Motors.Any(e => e.Id == id);
        }
    }
}