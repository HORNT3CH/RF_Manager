using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RF_Manager.Data;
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

        private async Task SendRfOutForRepairEmailAsync(RfUnit rfUnit, string triggeredFrom)
        {
            var rfNumber = rfUnit.RfNumber ?? string.Empty;
            var serialNumber = rfUnit.SerialNumber ?? string.Empty;
            var ipAddress = rfUnit.IpAddress ?? string.Empty;
            var location = rfUnit.Location.ToString();
            var screenSize = rfUnit.ScreenSize ?? string.Empty;
            var comments = rfUnit.Comments ?? string.Empty;

            var sql = @"
        EXEC dbo.usp_EmailRfOutForRepair
            @RfNumber = {0},
            @SerialNumber = {1},
            @IpAddress = {2},
            @Location = {3},
            @ScreenSize = {4},
            @Comments = {5},
            @TriggeredFrom = {6}";

            await _context.Database.ExecuteSqlRawAsync(
                sql,
                rfNumber,
                serialNumber,
                ipAddress,
                location,
                screenSize,
                comments,
                triggeredFrom);
        }

        public async Task<IActionResult> Index(CompanyLocation selectedLocation = CompanyLocation.Hesperia)
        {
            var vm = new RfAssignmentsDashboardViewModel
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

                ActiveRfCount = await _context.RfUnits
                    .CountAsync(r => r.Location == selectedLocation && r.Status == RfUnitStatus.Active),

                StorageRfCount = await _context.RfUnits
                    .CountAsync(r => r.Location == selectedLocation && r.Status == RfUnitStatus.Storage),

                OutOfServiceRfCount = await _context.RfUnits
                    .CountAsync(r => r.Location == selectedLocation && r.Status == RfUnitStatus.OutOfService),

                OutForRepairRfCount = await _context.RfUnits
                    .CountAsync(r => r.Location == selectedLocation && r.Status == RfUnitStatus.OutForRepair),

                CurrentlyAssignedRfCount = await _context.RfUnits
                    .CountAsync(r => r.Location == selectedLocation && r.IsAssigned),

                OpenAssignments = await _context.RfAssignments
                    .Include(a => a.RfUnit)
                    .Include(a => a.Motor)
                    .Where(a => a.ReturnedDate == null && a.RfUnit.Location == selectedLocation)
                    .OrderBy(a => a.RfUnit.RfNumber)
                    .ToListAsync(),

                OutOfServiceUnits = await _context.RfUnits
                    .Where(r => r.Location == selectedLocation && r.Status == RfUnitStatus.OutOfService)
                    .OrderBy(r => r.RfNumber)
                    .ToListAsync(),

                OutForRepairUnits = await _context.RfUnits
                    .Where(r => r.Location == selectedLocation && r.Status == RfUnitStatus.OutForRepair)
                    .OrderBy(r => r.RfNumber)
                    .ToListAsync(),

                StorageUnits = await _context.RfUnits
                    .Where(r => r.Location == selectedLocation && r.Status == RfUnitStatus.Storage)
                    .OrderBy(r => r.RfNumber)
                    .ToListAsync(),

                AvailableUnits = await _context.RfUnits
                    .Where(r => r.Location == selectedLocation
                                && r.Status == RfUnitStatus.Active
                                && !r.IsAssigned)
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

        public async Task<IActionResult> Create(CompanyLocation selectedLocation = CompanyLocation.Hesperia)
        {
            var vm = new RfAssignmentCreateViewModel
            {
                AssignmentDate = DateTime.Today,
                SelectedLocation = selectedLocation
            };

            await PopulateDropdowns(vm, selectedLocation);

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RfAssignmentCreateViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdowns(vm, vm.SelectedLocation);
                return View(vm);
            }

            var rfUnit = await _context.RfUnits.FindAsync(vm.RfUnitId);
            if (rfUnit == null)
            {
                ModelState.AddModelError("", "Selected RF Unit was not found.");
                await PopulateDropdowns(vm, vm.SelectedLocation);
                return View(vm);
            }

            var motor = await _context.Motors.FindAsync(vm.MotorId);
            if (motor == null)
            {
                ModelState.AddModelError("", "Selected Motor was not found.");
                await PopulateDropdowns(vm, vm.SelectedLocation);
                return View(vm);
            }

            // Warehouse safety checks
            if (rfUnit.Location != vm.SelectedLocation)
            {
                ModelState.AddModelError("", "The selected RF Unit does not belong to the selected warehouse.");
                await PopulateDropdowns(vm, vm.SelectedLocation);
                return View(vm);
            }

            if (motor.Location != vm.SelectedLocation)
            {
                ModelState.AddModelError("", "The selected Motor does not belong to the selected warehouse.");
                await PopulateDropdowns(vm, vm.SelectedLocation);
                return View(vm);
            }

            if (rfUnit.Location != motor.Location)
            {
                ModelState.AddModelError("", "The selected RF Unit and Motor are in different warehouses.");
                await PopulateDropdowns(vm, vm.SelectedLocation);
                return View(vm);
            }

            if (rfUnit.Status != RfUnitStatus.Active && rfUnit.Status != RfUnitStatus.Storage)
            {
                ModelState.AddModelError("", "Only Active or Storage RF Units can be assigned.");
                await PopulateDropdowns(vm, vm.SelectedLocation);
                return View(vm);
            }

            if (rfUnit.IsAssigned)
            {
                ModelState.AddModelError("", "This RF Unit is already assigned.");
                await PopulateDropdowns(vm, vm.SelectedLocation);
                return View(vm);
            }

            var openAssignmentForMotor = await _context.RfAssignments
                .AnyAsync(a => a.MotorId == vm.MotorId && a.ReturnedDate == null);

            if (openAssignmentForMotor)
            {
                ModelState.AddModelError("", "This Motor already has an open RF assignment.");
                await PopulateDropdowns(vm, vm.SelectedLocation);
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

            return RedirectToAction(nameof(Index), new { selectedLocation = vm.SelectedLocation });
        }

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

            var rfUnit = await _context.RfUnits.FindAsync(rfAssignment.RfUnitId);
            return RedirectToAction(nameof(Index), new { selectedLocation = rfUnit?.Location ?? CompanyLocation.Hesperia });
        }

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

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var rfAssignment = await _context.RfAssignments
                .Include(a => a.RfUnit)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (rfAssignment != null)
            {
                int rfUnitId = rfAssignment.RfUnitId;
                var location = rfAssignment.RfUnit?.Location ?? CompanyLocation.Hesperia;

                _context.RfAssignments.Remove(rfAssignment);
                await _context.SaveChangesAsync();

                await SyncRfUnitAssignedState(rfUnitId);

                return RedirectToAction(nameof(Index), new { selectedLocation = location });
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkOutForRepair(int id)
        {
            var rfUnit = await _context.RfUnits.FindAsync(id);

            if (rfUnit == null)
            {
                return NotFound();
            }

            var location = rfUnit.Location;

            var openAssignment = await _context.RfAssignments
                .Include(a => a.Motor)
                .Where(a => a.RfUnitId == id && a.ReturnedDate == null)
                .OrderByDescending(a => a.AssignmentDate)
                .FirstOrDefaultAsync();

            var holdingItem = new RfDeviceHolding
            {
                RfUnitId = rfUnit.Id,
                SerialNumber = rfUnit.SerialNumber ?? string.Empty,
                IpAddress = rfUnit.IpAddress,
                Location = rfUnit.Location,
                ScreenSize = rfUnit.ScreenSize,
                HoldingStatus = RfHoldingStatus.OutForRepair,
                DateEntered = DateTime.Now,
                Notes = "Created from RF assignment dashboard."
            };

            _context.RfDeviceHolding.Add(holdingItem);

            // Keep the RF Unit record intact, just mark it as out for repair
            rfUnit.Status = RfUnitStatus.OutForRepair;
            rfUnit.IsAssigned = false;

            // Remove the open assignment record completely
            if (openAssignment != null)
            {
                _context.RfAssignments.Remove(openAssignment);
            }

            await _context.SaveChangesAsync();

            await SendRfOutForRepairEmailAsync(rfUnit, "RfAssignments.MarkOutForRepair");

            return RedirectToAction(nameof(Index), new { selectedLocation = location });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MoveToStorage(int id)
        {
            var rfUnit = await _context.RfUnits.FindAsync(id);

            if (rfUnit == null)
            {
                return NotFound();
            }

            var location = rfUnit.Location;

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

            return RedirectToAction(nameof(Index), new { selectedLocation = location });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReturnFromRepairToStorage(int id)
        {
            var rfUnit = await _context.RfUnits.FindAsync(id);

            if (rfUnit == null)
            {
                return NotFound();
            }

            var location = rfUnit.Location;

            rfUnit.Status = RfUnitStatus.Storage;
            rfUnit.IsAssigned = false;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index), new { selectedLocation = location });
        }

        private bool RfAssignmentExists(int id)
        {
            return _context.RfAssignments.Any(e => e.Id == id);
        }

        private async Task PopulateDropdowns(RfAssignmentCreateViewModel vm, CompanyLocation selectedLocation)
        {
            vm.LocationOptions = Enum.GetValues(typeof(CompanyLocation))
                .Cast<CompanyLocation>()
                .Select(l => new SelectListItem
                {
                    Value = l.ToString(),
                    Text = l.ToString(),
                    Selected = l == selectedLocation
                })
                .ToList();

            vm.RfUnits = await _context.RfUnits
                .Where(r => r.Location == selectedLocation
                            && !r.IsAssigned
                            && (r.Status == RfUnitStatus.Active || r.Status == RfUnitStatus.Storage))
                .OrderBy(r => r.Status)
                .ThenBy(r => r.RfNumber)
                .Select(r => new SelectListItem
                {
                    Value = r.Id.ToString(),
                    Text = $"{r.RfNumber} ({r.Status})"
                })
                .ToListAsync();

            vm.Motors = await _context.Motors
                .Where(m => m.Location == selectedLocation
                            && !_context.RfAssignments.Any(a => a.MotorId == m.Id && a.ReturnedDate == null))
                .OrderBy(m => m.MotorId)
                .Select(m => new SelectListItem
                {
                    Value = m.Id.ToString(),
                    Text = $"{m.MotorId} - {m.Department} - {m.Make} {m.Model}"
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

            if (rfUnit.Status == RfUnitStatus.OutForRepair
                || rfUnit.Status == RfUnitStatus.Storage
                || rfUnit.Status == RfUnitStatus.OutOfService)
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