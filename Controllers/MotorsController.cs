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
                    .Include(m => m.RfAssignments)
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
            motor.MotorId = motor.MotorId?.Trim().ToUpper();

            if (await _context.Motors.AnyAsync(m => m.MotorId == motor.MotorId))
            {
                ModelState.AddModelError(nameof(motor.MotorId), "That Motor ID already exists. Please enter a different Motor ID.");
            }

            if (!ModelState.IsValid)
            {
                return View(motor);
            }

            try
            {
                _context.Add(motor);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index), new { selectedLocation = motor.Location });
            }
            catch (DbUpdateException ex)
            {
                if (ex.InnerException?.Message.Contains("IX_Motors_MotorId") == true
                    || ex.InnerException?.Message.Contains("duplicate") == true
                    || ex.InnerException?.Message.Contains("2601") == true
                    || ex.InnerException?.Message.Contains("2627") == true)
                {
                    ModelState.AddModelError(nameof(motor.MotorId), "That Motor ID already exists. Please enter a different Motor ID.");
                    return View(motor);
                }

                throw;
            }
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
        public async Task<IActionResult> Edit(int id, [Bind("Id,MotorId,Make,Model,SerialNumber,EquipmentType,Location,Department")] Motor formModel)
        {
            if (id != formModel.Id)
            {
                return NotFound();
            }

            formModel.MotorId = formModel.MotorId?.Trim().ToUpper();

            var existingMotor = await _context.Motors
                .FirstOrDefaultAsync(m => m.Id == id);

            if (existingMotor == null)
            {
                return NotFound();
            }

            if (await _context.Motors.AnyAsync(m => m.MotorId == formModel.MotorId && m.Id != formModel.Id))
            {
                ModelState.AddModelError(nameof(formModel.MotorId), "That Motor ID already exists. Please enter a different Motor ID.");
            }

            if (!ModelState.IsValid)
            {
                return View(formModel);
            }

            try
            {
                var hasOpenAssignment = await _context.RfAssignments
                    .AnyAsync(a => a.MotorId == existingMotor.Id && a.ReturnedDate == null);

                if (hasOpenAssignment)
                {
                    ModelState.AddModelError("", "Cannot edit a motor that is currently assigned.");
                    return View(formModel);
                }

                existingMotor.MotorId = formModel.MotorId;
                existingMotor.Make = formModel.Make;
                existingMotor.Model = formModel.Model;
                existingMotor.SerialNumber = formModel.SerialNumber;
                existingMotor.EquipmentType = formModel.EquipmentType;
                existingMotor.Location = formModel.Location;
                existingMotor.Department = formModel.Department;

                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Motors.AnyAsync(e => e.Id == formModel.Id))
                {
                    return NotFound();
                }

                ModelState.AddModelError("", "This motor was changed by another process. Please reload the page and try again.");
                return View(formModel);
            }
            catch (DbUpdateException ex)
            {
                if (ex.InnerException?.Message.Contains("IX_Motors_MotorId") == true
                    || ex.InnerException?.Message.Contains("duplicate") == true
                    || ex.InnerException?.Message.Contains("2601") == true
                    || ex.InnerException?.Message.Contains("2627") == true)
                {
                    ModelState.AddModelError(nameof(formModel.MotorId), "That Motor ID already exists. Please enter a different Motor ID.");
                    return View(formModel);
                }

                throw;
            }

            return RedirectToAction(nameof(Index), new { selectedLocation = existingMotor.Location });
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