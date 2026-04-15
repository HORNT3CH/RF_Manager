using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RF_Manager.Models;
using RF_Manager.ViewModels;
using static RF_Manager.Models.Enums;

namespace RF_Manager.Controllers
{
    public class RfAssignmentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RfAssignmentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: RfAssignments
        public async Task<IActionResult> Index()
        {
            var vm = new RfAssignmentsDashboardViewModel
            {
                ActiveRfCount = await _context.RfUnits
                    .CountAsync(r => r.Status == RfUnitStatus.Active),

                StorageRfCount = await _context.RfUnits
                    .CountAsync(r => r.Status == RfUnitStatus.Storage),

                OutForRepairRfCount = await _context.RfUnits
                    .CountAsync(r => r.Status == RfUnitStatus.OutForRepair),

                CurrentlyAssignedRfCount = await _context.RfUnits
                    .CountAsync(r => r.IsAssigned),

                OpenAssignments = await _context.RfAssignments
                    .Include(a => a.RfUnit)
                    .Include(a => a.Motor)
                    .Where(a => a.ReturnedDate == null)
                    .OrderByDescending(a => a.AssignmentDate)
                    .ToListAsync(),

                OutForRepairUnits = await _context.RfUnits
                    .Where(r => r.Status == RfUnitStatus.OutForRepair)
                    .OrderBy(r => r.RfNumber)
                    .ToListAsync(),

                StorageUnits = await _context.RfUnits
                    .Where(r => r.Status == RfUnitStatus.Storage)
                    .OrderBy(r => r.RfNumber)
                    .ToListAsync(),

                AvailableUnits = await _context.RfUnits
                    .Where(r => r.Status == RfUnitStatus.Active && !r.IsAssigned)
                    .OrderBy(r => r.RfNumber)
                    .ToListAsync()
            };

            return View(vm);
        }

        // GET: RfAssignments/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var rfAssignment = await _context.RfAssignments
                .Include(r => r.RfUnit)
                .Include(r => r.Motor)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (rfAssignment == null)
            {
                return NotFound();
            }

            return View(rfAssignment);
        }

        // GET: RfAssignments/Create
        public async Task<IActionResult> Create()
        {
            var vm = new RfAssignmentCreateViewModel
            {
                AssignmentDate = DateTime.Today
            };

            await PopulateDropdowns(vm);

            return View(vm);
        }

        // POST: RfAssignments/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RfAssignmentCreateViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdowns(vm);
                return View(vm);
            }

            var rfUnit = await _context.RfUnits.FindAsync(vm.RfUnitId);
            if (rfUnit == null)
            {
                ModelState.AddModelError("", "Selected RF Unit was not found.");
                await PopulateDropdowns(vm);
                return View(vm);
            }

            var motor = await _context.Motors.FindAsync(vm.MotorId);
            if (motor == null)
            {
                ModelState.AddModelError("", "Selected Motor was not found.");
                await PopulateDropdowns(vm);
                return View(vm);
            }

            if (rfUnit.Status != RfUnitStatus.Active)
            {
                ModelState.AddModelError("", "Only Active RF Units can be assigned.");
                await PopulateDropdowns(vm);
                return View(vm);
            }

            if (rfUnit.IsAssigned)
            {
                ModelState.AddModelError("", "This RF Unit is already assigned.");
                await PopulateDropdowns(vm);
                return View(vm);
            }

            var openAssignmentForMotor = await _context.RfAssignments
                .AnyAsync(a => a.MotorId == vm.MotorId && a.ReturnedDate == null);

            if (openAssignmentForMotor)
            {
                ModelState.AddModelError("", "This Motor already has an open RF assignment.");
                await PopulateDropdowns(vm);
                return View(vm);
            }

            var assignment = new RfAssignment
            {
                RfUnitId = vm.RfUnitId,
                MotorId = vm.MotorId,
                AssignmentDate = vm.AssignmentDate,
                Notes = vm.Notes
            };

            _context.RfAssignments.Add(assignment);

            rfUnit.IsAssigned = true;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // GET: RfAssignments/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var rfAssignment = await _context.RfAssignments
                .Include(a => a.RfUnit)
                .Include(a => a.Motor)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (rfAssignment == null)
            {
                return NotFound();
            }

            return View(rfAssignment);
        }

        // POST: RfAssignments/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,RfUnitId,MotorId,AssignmentDate,ReturnedDate,Notes")] RfAssignment rfAssignment)
        {
            if (id != rfAssignment.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                await LoadNavProperties(rfAssignment);
                return View(rfAssignment);
            }

            try
            {
                _context.Update(rfAssignment);
                await _context.SaveChangesAsync();

                await SyncRfUnitAssignedState(rfAssignment.RfUnitId);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!RfAssignmentExists(rfAssignment.Id))
                {
                    return NotFound();
                }

                throw;
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: RfAssignments/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var rfAssignment = await _context.RfAssignments
                .Include(r => r.RfUnit)
                .Include(r => r.Motor)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (rfAssignment == null)
            {
                return NotFound();
            }

            return View(rfAssignment);
        }

        // POST: RfAssignments/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var rfAssignment = await _context.RfAssignments.FindAsync(id);
            if (rfAssignment != null)
            {
                int rfUnitId = rfAssignment.RfUnitId;

                _context.RfAssignments.Remove(rfAssignment);
                await _context.SaveChangesAsync();

                await SyncRfUnitAssignedState(rfUnitId);
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: RfAssignments/MarkOutForRepair
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkOutForRepair(int id)
        {
            var rfUnit = await _context.RfUnits.FindAsync(id);

            if (rfUnit == null)
            {
                return NotFound();
            }

            rfUnit.Status = RfUnitStatus.OutForRepair;
            rfUnit.IsAssigned = false;

            var openAssignment = await _context.RfAssignments
                .Where(a => a.RfUnitId == id && a.ReturnedDate == null)
                .OrderByDescending(a => a.AssignmentDate)
                .FirstOrDefaultAsync();

            if (openAssignment != null)
            {
                openAssignment.ReturnedDate = DateTime.Now;

                if (string.IsNullOrWhiteSpace(openAssignment.Notes))
                {
                    openAssignment.Notes = "Marked out for repair.";
                }
                else
                {
                    openAssignment.Notes += " | Marked out for repair.";
                }
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // POST: RfAssignments/MoveToStorage
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MoveToStorage(int id)
        {
            var rfUnit = await _context.RfUnits.FindAsync(id);

            if (rfUnit == null)
            {
                return NotFound();
            }

            rfUnit.Status = RfUnitStatus.Storage;
            rfUnit.IsAssigned = false;

            var openAssignment = await _context.RfAssignments
                .Where(a => a.RfUnitId == id && a.ReturnedDate == null)
                .OrderByDescending(a => a.AssignmentDate)
                .FirstOrDefaultAsync();

            if (openAssignment != null)
            {
                openAssignment.ReturnedDate = DateTime.Now;

                if (string.IsNullOrWhiteSpace(openAssignment.Notes))
                {
                    openAssignment.Notes = "Returned to storage.";
                }
                else
                {
                    openAssignment.Notes += " | Returned to storage.";
                }
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // POST: RfAssignments/ReturnFromRepairToStorage
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReturnFromRepairToStorage(int id)
        {
            var rfUnit = await _context.RfUnits.FindAsync(id);

            if (rfUnit == null)
            {
                return NotFound();
            }

            rfUnit.Status = RfUnitStatus.Storage;
            rfUnit.IsAssigned = false;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private bool RfAssignmentExists(int id)
        {
            return _context.RfAssignments.Any(e => e.Id == id);
        }

        private async Task PopulateDropdowns(RfAssignmentCreateViewModel vm)
        {
            vm.RfUnits = await _context.RfUnits
                .Where(r => r.Status == RfUnitStatus.Active && !r.IsAssigned)
                .OrderBy(r => r.RfNumber)
                .Select(r => new SelectListItem
                {
                    Value = r.Id.ToString(),
                    Text = r.RfNumber
                })
                .ToListAsync();

            vm.Motors = await _context.Motors
                .OrderBy(m => m.MotorId)
                .Select(m => new SelectListItem
                {
                    Value = m.Id.ToString(),
                    Text = m.MotorId + " - " + (m.Make ?? "") + " " + (m.Model ?? "")
                })
                .ToListAsync();
        }

        private async Task LoadNavProperties(RfAssignment assignment)
        {
            assignment.RfUnit = await _context.RfUnits.FindAsync(assignment.RfUnitId);
            assignment.Motor = await _context.Motors.FindAsync(assignment.MotorId);
        }

        private async Task SyncRfUnitAssignedState(int rfUnitId)
        {
            var rfUnit = await _context.RfUnits.FindAsync(rfUnitId);
            if (rfUnit == null)
            {
                return;
            }

            if (rfUnit.Status == RfUnitStatus.OutForRepair || rfUnit.Status == RfUnitStatus.Storage)
            {
                rfUnit.IsAssigned = false;
            }
            else
            {
                rfUnit.IsAssigned = await _context.RfAssignments
                    .AnyAsync(a => a.RfUnitId == rfUnitId && a.ReturnedDate == null);
            }

            await _context.SaveChangesAsync();
        }
    }
}