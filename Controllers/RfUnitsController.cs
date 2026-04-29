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
            rfUnit.RfNumber = rfUnit.RfNumber?.Trim().ToUpper();

            if (await _context.RfUnits.AnyAsync(r => r.RfNumber == rfUnit.RfNumber))
            {
                ModelState.AddModelError(nameof(rfUnit.RfNumber), "That RF Number already exists. Please enter a different RF Number.");
            }

            if (ModelState.IsValid)
            {
                rfUnit.IsAssigned = false;

                try
                {
                    _context.Add(rfUnit);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index), new { selectedLocation = rfUnit.Location });
                }
                catch (DbUpdateException)
                {
                    ModelState.AddModelError(nameof(rfUnit.RfNumber), "That RF Number already exists. Please enter a different RF Number.");
                }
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
        public async Task<IActionResult> Edit(int id, [Bind("Id,RfNumber,IpAddress,SerialNumber,Status,Location,ScreenSize,Comments")] RfUnit formModel)
        {
            if (id != formModel.Id)
            {
                return NotFound();
            }

            formModel.RfNumber = formModel.RfNumber?.Trim().ToUpper();

            var existingRfUnit = await _context.RfUnits
                .FirstOrDefaultAsync(r => r.Id == id);

            if (existingRfUnit == null)
            {
                return NotFound();
            }

            if (await _context.RfUnits.AnyAsync(r => r.RfNumber == formModel.RfNumber && r.Id != formModel.Id))
            {
                ModelState.AddModelError(nameof(formModel.RfNumber), "That RF Number already exists. Please enter a different RF Number.");
            }

            if (!ModelState.IsValid)
            {
                return View(formModel);
            }

            try
            {
                var oldStatus = existingRfUnit.Status;

                var hasOpenAssignment = await _context.RfAssignments
                    .AnyAsync(a => a.RfUnitId == existingRfUnit.Id && a.ReturnedDate == null);

                existingRfUnit.RfNumber = formModel.RfNumber;
                existingRfUnit.IpAddress = formModel.IpAddress;
                existingRfUnit.SerialNumber = formModel.SerialNumber;
                existingRfUnit.Status = formModel.Status;
                existingRfUnit.Location = formModel.Location;
                existingRfUnit.ScreenSize = formModel.ScreenSize;
                existingRfUnit.Comments = formModel.Comments;

                if (existingRfUnit.Status == RfUnitStatus.OutForRepair
                    || existingRfUnit.Status == RfUnitStatus.Storage
                    || existingRfUnit.Status == RfUnitStatus.OutOfService)
                {
                    existingRfUnit.IsAssigned = false;
                }
                else
                {
                    existingRfUnit.IsAssigned = hasOpenAssignment;
                }

                // If status changed INTO OutForRepair, create RF Holding record
                if (oldStatus != RfUnitStatus.OutForRepair &&
                    existingRfUnit.Status == RfUnitStatus.OutForRepair)
                {
                    var holdingAlreadyExists = await _context.RfDeviceHolding.AnyAsync(h =>
                        h.DateResolved == null &&
                        (
                            h.RfUnitId == existingRfUnit.Id ||
                            (!string.IsNullOrEmpty(existingRfUnit.SerialNumber) && h.SerialNumber == existingRfUnit.SerialNumber)
                        ));

                    if (!holdingAlreadyExists)
                    {
                        var holdingItem = new RfDeviceHolding
                        {
                            RfUnitId = existingRfUnit.Id,
                            SerialNumber = existingRfUnit.SerialNumber ?? string.Empty,
                            IpAddress = existingRfUnit.IpAddress,
                            Location = existingRfUnit.Location,
                            ScreenSize = existingRfUnit.ScreenSize,
                            HoldingStatus = RfHoldingStatus.OutForRepair,
                            DateEntered = DateTime.Now,
                            Notes = "Created from RF Unit edit screen."
                        };

                        _context.RfDeviceHolding.Add(holdingItem);
                    }
                }

                await _context.SaveChangesAsync();

                if (oldStatus != RfUnitStatus.OutForRepair &&
                    existingRfUnit.Status == RfUnitStatus.OutForRepair)
                {
                    await SendRfOutForRepairEmailAsync(existingRfUnit, "RfUnits.Edit");
                }
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.RfUnits.AnyAsync(e => e.Id == formModel.Id))
                {
                    return NotFound();
                }

                ModelState.AddModelError("", "This RF Unit was changed by another process. Please reload the page and try again.");
                return View(formModel);
            }
            catch (DbUpdateException ex)
            {
                if (ex.InnerException?.Message.Contains("IX_RfUnits_RfNumber") == true
                    || ex.InnerException?.Message.Contains("duplicate") == true
                    || ex.InnerException?.Message.Contains("2601") == true
                    || ex.InnerException?.Message.Contains("2627") == true)
                {
                    ModelState.AddModelError(nameof(formModel.RfNumber), "That RF Number already exists. Please enter a different RF Number.");
                    return View(formModel);
                }

                throw;
            }

            return RedirectToAction(nameof(Index), new { selectedLocation = existingRfUnit.Location });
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