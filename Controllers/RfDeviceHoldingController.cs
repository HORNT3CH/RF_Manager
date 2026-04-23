using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RF_Manager.Data;
using RF_Manager.Models;
using RF_Manager.ViewModels;
using static RF_Manager.Models.Enums;

namespace RF_Manager.Controllers
{
    public class RfDeviceHoldingController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RfDeviceHoldingController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(CompanyLocation selectedLocation = CompanyLocation.Hesperia)
        {
            var items = await _context.RfDeviceHolding
                .Where(x => x.Location == selectedLocation && x.DateResolved == null)
                .OrderBy(x => x.HoldingStatus)
                .ThenBy(x => x.SerialNumber)
                .ToListAsync();

            var vm = new RfDeviceHoldingDashboardViewModel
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

                NotConfiguredCount = items.Count(x => x.HoldingStatus == RfHoldingStatus.NotConfigured),
                OutForRepairCount = items.Count(x => x.HoldingStatus == RfHoldingStatus.OutForRepair),
                FixedInHouseCount = items.Count(x => x.HoldingStatus == RfHoldingStatus.FixedInHouse),
                ReadyToConfigureCount = items.Count(x => x.HoldingStatus == RfHoldingStatus.ReadyToConfigure),
                ReadyToDeployCount = items.Count(x => x.HoldingStatus == RfHoldingStatus.ReadyToDeploy),

                Items = items
            };

            return View(vm);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var item = await _context.RfDeviceHolding.FirstOrDefaultAsync(x => x.Id == id);
            if (item == null) return NotFound();

            return View(item);
        }

        public IActionResult Create()
        {
            var model = new RfDeviceHolding
            {
                Location = CompanyLocation.Hesperia,
                HoldingStatus = RfHoldingStatus.NotConfigured,
                DateEntered = DateTime.Today
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,RfUnitId,SerialNumber,IpAddress,Location,ScreenSize,HoldingStatus,DateEntered,DateResolved,Vendor,Notes")] RfDeviceHolding item)
        {
            if (!ModelState.IsValid)
            {
                return View(item);
            }

            _context.RfDeviceHolding.Add(item);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index), new { selectedLocation = item.Location });
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var item = await _context.RfDeviceHolding.FindAsync(id);
            if (item == null) return NotFound();

            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,RfUnitId,SerialNumber,IpAddress,Location,ScreenSize,HoldingStatus,DateEntered,DateResolved,Vendor,Notes")] RfDeviceHolding item)
        {
            if (id != item.Id) return NotFound();

            if (!ModelState.IsValid)
            {
                return View(item);
            }

            try
            {
                _context.Update(item);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.RfDeviceHolding.Any(e => e.Id == item.Id))
                {
                    return NotFound();
                }

                throw;
            }

            return RedirectToAction(nameof(Index), new { selectedLocation = item.Location });
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var item = await _context.RfDeviceHolding.FirstOrDefaultAsync(x => x.Id == id);
            if (item == null) return NotFound();

            return View(item);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var item = await _context.RfDeviceHolding.FindAsync(id);
            if (item != null)
            {
                var location = item.Location;
                _context.RfDeviceHolding.Remove(item);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index), new { selectedLocation = location });
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> ReturnToActive(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var item = await _context.RfDeviceHolding.FindAsync(id);
            if (item == null)
            {
                return NotFound();
            }

            var vm = new RfHoldingReturnToActiveViewModel
            {
                Id = item.Id,
                Location = item.Location,
                SerialNumber = item.SerialNumber,
                ScreenSize = item.ScreenSize,
                IpAddress = item.IpAddress,
                Notes = item.Notes
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReturnToActive(RfHoldingReturnToActiveViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                return View(vm);
            }

            vm.RfNumber = vm.RfNumber?.Trim().ToUpper();

            var holdingItem = await _context.RfDeviceHolding.FindAsync(vm.Id);
            if (holdingItem == null)
            {
                return NotFound();
            }

            var rfNumberExists = await _context.RfUnits
                .AnyAsync(r => r.RfNumber == vm.RfNumber);

            if (rfNumberExists)
            {
                ModelState.AddModelError(nameof(vm.RfNumber), "That RF Number is already in use.");
                return View(vm);
            }

            var serialExists = await _context.RfUnits
                .AnyAsync(r => r.SerialNumber == vm.SerialNumber);

            if (serialExists)
            {
                ModelState.AddModelError(nameof(vm.SerialNumber), "That Serial Number already exists in active RF Units.");
                return View(vm);
            }

            var rfUnit = new RfUnit
            {
                RfNumber = vm.RfNumber,
                SerialNumber = vm.SerialNumber,
                IpAddress = vm.IpAddress,
                Location = vm.Location,
                ScreenSize = vm.ScreenSize,
                Status = RfUnitStatus.Storage,
                IsAssigned = false,
                Comments = $"Returned from RF Holding on {DateTime.Now:MM/dd/yyyy}. {vm.Notes}"
            };

            _context.RfUnits.Add(rfUnit);

            holdingItem.DateResolved = DateTime.Now;

            if (string.IsNullOrWhiteSpace(holdingItem.Notes))
            {
                holdingItem.Notes = $"Returned to active inventory as RF {vm.RfNumber} in Storage.";
            }
            else
            {
                holdingItem.Notes += $" | Returned to active inventory as RF {vm.RfNumber} in Storage.";
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index), new { selectedLocation = vm.Location });
        }
    }
}