using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;
using System.Globalization;
using System.Security.Claims;

namespace Nexus.SystemManage.Areas.StoreStaff.Controllers;

[Area("StoreStaff")]
[Authorize(Roles = "StoreStaff")]
public class OrderController : Controller
{
    private readonly NexusDbContext _context;
    private readonly ILogger<OrderController> _logger;
    private readonly UserManager<ApplicationUser> _userManager;

    public OrderController(NexusDbContext context, ILogger<OrderController> logger, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _logger = logger;
        _userManager = userManager;
    }

    public IActionResult Index()
    {
        return RedirectToAction(nameof(OrderList));
    }

    public async Task<IActionResult> OrderList(
        string status = "pending",
        string? keyword = null,
        int? storeId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        var parsedStatus = ParseStatus(status) ?? OrderStatus.Pending;
        var staffStoreId = await GetCurrentStoreIdAsync();

        if (staffStoreId.HasValue)
        {
            storeId = staffStoreId;
        }

        var query = _context.Orders
            .Include(o => o.Customer)
            .Include(o => o.Plans)
                .ThenInclude(p => p.Service)
            .Include(o => o.Store)
            .AsQueryable();

        query = query.Where(o => o.Status == parsedStatus);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            keyword = keyword.Trim();
            query = query.Where(o =>
                o.OrderNumber.Contains(keyword) ||
                o.Customer.FullName.Contains(keyword) ||
                o.Customer.PhoneNumber.Contains(keyword));
        }

        if (storeId.HasValue)
        {
            query = query.Where(o => o.StoreId == storeId.Value);
        }

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(o => o.OrderDate >= start);
        }

        if (toDate.HasValue)
        {
            var end = toDate.Value.Date.AddDays(1).AddTicks(-1);
            query = query.Where(o => o.OrderDate <= end);
        }

        var orders = await query
            .OrderByDescending(o => o.CreatedDate)
            .ToListAsync();

        var countsQuery = _context.Orders
            .Where(o => o.Status == OrderStatus.Pending
                        || o.Status == OrderStatus.Confirmed
                        || o.Status == OrderStatus.Cancelled);

        if (staffStoreId.HasValue)
        {
            countsQuery = countsQuery.Where(o => o.StoreId == staffStoreId.Value);
        }

        var counts = await countsQuery
            .GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        ViewBag.StatusCounts = counts.ToDictionary(k => k.Status, v => v.Count);
        ViewBag.SelectedStatus = parsedStatus;
        ViewBag.StatusKey = status;
        ViewBag.Keyword = keyword ?? string.Empty;
        ViewBag.SelectedStore = storeId;
        ViewBag.FromDate = fromDate;
        ViewBag.ToDate = toDate;
        ViewBag.UserStoreId = staffStoreId;
        var storeQuery = _context.Stores.Where(s => s.IsActive);
        if (staffStoreId.HasValue)
        {
            storeQuery = storeQuery.Where(s => s.Id == staffStoreId.Value);
        }
        ViewBag.StoreOptions = await storeQuery
            .OrderBy(s => s.Name)
            .Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = $"{s.Name} ({s.CityCode})"
            }).ToListAsync();

        return View("~/Areas/StoreStaff/Views/Components/Orders.cshtml", orders);
    }

    public async Task<IActionResult> Review(int id)
    {
        var order = await GetOrderDetailsAsync(id);
        if (order == null)
        {
            return NotFound();
        }

        ViewBag.CanModify = order.Status == OrderStatus.Pending;
        await LoadAssignmentDataAsync(order);
        ViewBag.PlanOptions = await BuildPlanSelectListAsync(order.PlansId);
        ViewBag.Activities = await LoadActivitiesAsync(order.Id);
        return View("~/Areas/StoreStaff/Views/Components/OrderReview.cshtml", order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDetails(int id, string installationAddress, DateTime? installationDate, string? notes)
    {
        var order = await GetOrderForEditingAsync(id);
        if (order == null)
        {
            return NotFound();
        }

        order.InstallationAddress = installationAddress?.Trim() ?? order.InstallationAddress;
        order.InstallationDate = installationDate;
        order.Notes = notes?.Trim() ?? string.Empty;
        order.UpdatedDate = DateTime.Now;

        AddOrderActivity(order, "Cập nhật", "Đã cập nhật thông tin lắp đặt/ghi chú.");

        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã cập nhật thông tin đơn hàng.";
        return RedirectToAction(nameof(Review), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int id)
    {
        var order = await GetOrderForEditingAsync(id);
        if (order == null)
        {
            return NotFound();
        }

        if (order.Status != OrderStatus.Pending)
        {
            TempData["Error"] = "Đơn hàng đã được xử lý trước đó.";
            return RedirectToAction(nameof(Review), new { id });
        }

        order.Status = OrderStatus.Confirmed;
        order.CancellationReason = null;
        order.UpdatedDate = DateTime.Now;
        AddOrderActivity(order, "Tiếp nhận", "Đơn hàng đã được tiếp nhận để xử lý.");

        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã tiếp nhận đơn hàng. Vui lòng gán kỹ thuật viên.";
        return RedirectToAction(nameof(Review), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["Error"] = "Vui lòng nhập lý do từ chối.";
            return RedirectToAction(nameof(Review), new { id });
        }

        var order = await GetOrderForEditingAsync(id);
        if (order == null)
        {
            return NotFound();
        }

        if (order.Status == OrderStatus.Cancelled)
        {
            TempData["Error"] = "Đơn hàng đã được hủy trước đó.";
            return RedirectToAction(nameof(Review), new { id });
        }

        order.Status = OrderStatus.Cancelled;
        order.CancellationReason = reason.Trim();
        order.UpdatedDate = DateTime.Now;
        AddOrderActivity(order, "Từ chối", $"Đơn hàng bị từ chối: {reason.Trim()}");

        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã từ chối đơn hàng và ghi nhận lý do.";
        return RedirectToAction(nameof(OrderList));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignEquipment(int id, int[] equipmentIds)
    {
        if (equipmentIds == null || equipmentIds.Length == 0)
        {
            TempData["Error"] = "Vui lòng chọn thiết bị để gán.";
            return RedirectToAction(nameof(Review), new { id });
        }

        var order = await GetOrderForEditingAsync(id);
        if (order == null)
        {
            return NotFound();
        }

        var equipments = await _context.Equipment
            .Where(e => equipmentIds.Contains(e.Id))
            .ToListAsync();

        if (equipments.Count == 0)
        {
            TempData["Error"] = "Không tìm thấy thiết bị hợp lệ.";
            return RedirectToAction(nameof(Review), new { id });
        }

        var assignedNames = new List<string>();

        foreach (var equipment in equipments)
        {
            if (equipment.Status != EquipmentStatus.InStock && equipment.Status != EquipmentStatus.Assigned)
            {
                continue;
            }

            equipment.OrderId = id;
            equipment.Status = EquipmentStatus.Assigned;
            equipment.UpdatedDate = DateTime.Now;
            assignedNames.Add(equipment.Name);
        }

        if (assignedNames.Any())
        {
            var names = string.Join(", ", assignedNames);
            AddOrderActivity(order, "Gán thiết bị", $"Đã gán thiết bị: {names}");
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã cập nhật danh sách thiết bị cho đơn.";
        return RedirectToAction(nameof(Review), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignTechnician(int id, int technicianProfileId, DateTime? scheduledStart, TechnicianTaskPriority priority, string? notes)
    {
        var staffStoreId = await GetCurrentStoreIdAsync();
        var orderQuery = _context.Orders
            .Include(o => o.Customer)
            .Include(o => o.TechnicianTasks)
            .AsQueryable();

        if (staffStoreId.HasValue)
        {
            orderQuery = orderQuery.Where(o => o.StoreId == staffStoreId.Value);
        }

        var order = await orderQuery.FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
        {
            return NotFound();
        }

        var technician = await _context.TechnicianProfiles
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Id == technicianProfileId);

        if (technician == null)
        {
            TempData["Error"] = "Không tìm thấy kỹ thuật viên.";
            return RedirectToAction(nameof(Review), new { id });
        }

        if (technician.PrimaryStoreId.HasValue && technician.PrimaryStoreId != order.StoreId)
        {
            TempData["Error"] = "Kỹ thuật viên được chọn không thuộc cửa hàng xử lý đơn.";
            return RedirectToAction(nameof(Review), new { id });
        }

        if (order.Status == OrderStatus.Cancelled)
        {
            TempData["Error"] = "Đơn đã bị hủy, không thể gán kỹ thuật viên.";
            return RedirectToAction(nameof(Review), new { id });
        }

        var startTime = scheduledStart ?? order.InstallationDate ?? DateTime.Now;

        order.TechnicianId = technician.UserId;
        order.Status = OrderStatus.Installation;
        order.UpdatedDate = DateTime.Now;

        var existingTask = await _context.TechnicianTasks
            .FirstOrDefaultAsync(t => t.OrderId == order.Id);

        if (existingTask == null)
        {
            var assignedEquipment = await _context.Equipment
                .Where(e => e.OrderId == order.Id)
                .Select(e => e.Name)
                .ToListAsync();

            var task = new TechnicianTask
            {
                OrderId = order.Id,
                TechnicianProfileId = technician.Id,
                TaskType = TechnicianTaskType.Installation,
                Status = TechnicianTaskStatus.Scheduled,
                Priority = priority,
                ScheduledStart = startTime,
                Location = order.InstallationAddress,
                CustomerContact = order.Customer.PhoneNumber,
                Notes = notes?.Trim() ?? string.Empty,
                RequiredEquipment = assignedEquipment.Any()
                    ? string.Join(", ", assignedEquipment)
                    : "Theo cấu hình gói"
            };

            _context.TechnicianTasks.Add(task);
        }
        else
        {
            existingTask.TechnicianProfileId = technician.Id;
            existingTask.Priority = priority;
            existingTask.ScheduledStart = startTime;
            existingTask.Status = TechnicianTaskStatus.Scheduled;
            existingTask.Notes = notes?.Trim() ?? existingTask.Notes;
            existingTask.UpdatedDate = DateTime.Now;
        }

        technician.Status = TechnicianStatus.Busy;
        technician.LastAssignedDate = DateTime.Now;

        AddOrderActivity(order, "Gán kỹ thuật", $"Đã gán kỹ thuật viên {technician.EmployeeCode} cho đơn.");

        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã gán kỹ thuật viên cho đơn hàng.";
        return RedirectToAction(nameof(Review), new { id });
    }

    public async Task<IActionResult> Create()
    {
        var staffStoreId = await GetCurrentStoreIdAsync();
        await LoadDropdownsAsync(staffStoreId);
        ViewBag.LockStoreSelection = staffStoreId.HasValue;
        ViewBag.ForcedStoreId = staffStoreId;

        var model = new PlanRegistrationInput
        {
            PreferredDate = DateTime.Today.AddDays(1),
            StoreId = staffStoreId ?? 0
        };

        return View("~/Areas/StoreStaff/Views/Components/OrderCreate.cshtml", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PlanRegistrationInput input)
    {
        var staffStoreId = await GetCurrentStoreIdAsync();
        if (staffStoreId.HasValue)
        {
            input.StoreId = staffStoreId.Value;
        }

        var plan = await _context.Plans.FirstOrDefaultAsync(p => p.Id == input.PlanId && p.IsActive);
        if (plan == null)
        {
            ModelState.AddModelError(nameof(input.PlanId), "Gói dịch vụ không hợp lệ.");
        }

        var store = await _context.Stores.FirstOrDefaultAsync(s => s.Id == input.StoreId && s.IsActive);
        if (store == null)
        {
            ModelState.AddModelError(nameof(input.StoreId), "Cửa hàng không hợp lệ.");
        }

        if (staffStoreId.HasValue && input.StoreId != staffStoreId.Value)
        {
            ModelState.AddModelError(nameof(input.StoreId), "Bạn không được phép tạo đơn cho cửa hàng khác.");
        }

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(staffStoreId);
            ViewBag.LockStoreSelection = staffStoreId.HasValue;
            ViewBag.ForcedStoreId = staffStoreId;
            return View("~/Areas/StoreStaff/Views/Components/OrderCreate.cshtml", input);
        }

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var customer = new Customer
            {
                FullName = input.CustomerName,
                PhoneNumber = input.Phone,
                Email = input.Email,
                NationalId = input.NationalId,
                Address = input.Address,
                CreatedDate = DateTime.Now,
                UpdatedDate = DateTime.Now,
                IsActive = true
            };

            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();

            var sequence = await _context.Orders.LongCountAsync() + 1;
            var orderNumber = OrderNumberGenerator.Generate(plan!.Type, sequence);

            var order = new Order
            {
                OrderNumber = orderNumber,
                CustomerId = customer.Id,
                PlansId = plan.Id,
                StoreId = store!.Id,
                Status = OrderStatus.Confirmed,
                InstallationAddress = input.Address,
                Notes = input.Notes ?? string.Empty,
                TotalAmount = plan.Price + plan.SecurityDeposit,
                SecurityDeposit = plan.SecurityDeposit,
                OrderDate = DateTime.Now,
                InstallationDate = input.PreferredDate,
                CreatedDate = DateTime.Now,
                UpdatedDate = DateTime.Now
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();
            AddOrderActivity(order, "Tạo đơn", $"Đơn được tạo tại cửa hàng {store!.Name}.");
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["Success"] = $"Đã tạo đơn hàng {orderNumber}.";
            return RedirectToAction(nameof(OrderList));
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Lỗi khi tạo đơn hàng trực tiếp.");
            ModelState.AddModelError(string.Empty, "Có lỗi xảy ra, vui lòng thử lại.");
            await LoadDropdownsAsync(staffStoreId);
            ViewBag.LockStoreSelection = staffStoreId.HasValue;
            ViewBag.ForcedStoreId = staffStoreId;
            return View("~/Areas/StoreStaff/Views/Components/OrderCreate.cshtml", input);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePlan(int id, int newPlanId)
    {
        var staffStoreId = await GetCurrentStoreIdAsync();
        var orderQuery = _context.Orders
            .Include(o => o.Plans)
            .Where(o => o.Id == id);

        if (staffStoreId.HasValue)
        {
            orderQuery = orderQuery.Where(o => o.StoreId == staffStoreId.Value);
        }

        var order = await orderQuery.FirstOrDefaultAsync();

        if (order == null)
        {
            return NotFound();
        }

        if (order.Status == OrderStatus.Cancelled)
        {
            TempData["Error"] = "Đơn đã bị hủy, không thể điều chỉnh gói.";
            return RedirectToAction(nameof(Review), new { id });
        }

        var plan = await _context.Plans
            .FirstOrDefaultAsync(p => p.Id == newPlanId && p.IsActive);

        if (plan == null)
        {
            TempData["Error"] = "Gói dịch vụ không hợp lệ.";
            return RedirectToAction(nameof(Review), new { id });
        }

        if (plan.Id == order.PlansId)
        {
            TempData["Info"] = "Đơn hàng đã sử dụng gói này.";
            return RedirectToAction(nameof(Review), new { id });
        }

        order.PlansId = plan.Id;
        order.TotalAmount = plan.Price + plan.SecurityDeposit;
        order.SecurityDeposit = plan.SecurityDeposit;
        order.UpdatedDate = DateTime.Now;

        AddOrderActivity(order, "Đổi gói", $"Đổi sang gói {plan.Name}.");

        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã cập nhật gói dịch vụ cho đơn hàng.";
        return RedirectToAction(nameof(Review), new { id });
    }

    private async Task<Order?> GetOrderDetailsAsync(int id)
    {
        var staffStoreId = await GetCurrentStoreIdAsync();
        var query = _context.Orders
            .Include(o => o.Customer)
            .Include(o => o.Plans)
                .ThenInclude(p => p.Service)
            .Include(o => o.Store)
            .Include(o => o.Technician)
            .Include(o => o.TechnicianTasks)
            .Include(o => o.Activities)
            .AsQueryable();

        if (staffStoreId.HasValue)
        {
            query = query.Where(o => o.StoreId == staffStoreId.Value);
        }

        return await query.FirstOrDefaultAsync(o => o.Id == id);
    }

    private async Task<Order?> GetOrderForEditingAsync(int id)
    {
        var staffStoreId = await GetCurrentStoreIdAsync();
        var query = _context.Orders.AsQueryable();
        if (staffStoreId.HasValue)
        {
            query = query.Where(o => o.StoreId == staffStoreId.Value);
        }
        return await query.FirstOrDefaultAsync(o => o.Id == id);
    }

    private async Task<IEnumerable<OrderActivity>> LoadActivitiesAsync(int orderId)
    {
        return await _context.OrderActivities
            .Where(a => a.OrderId == orderId)
            .OrderByDescending(a => a.CreatedDate)
            .Take(20)
            .ToListAsync();
    }

    private static OrderStatus? ParseStatus(string status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return null;
        }

        status = status.Trim().ToLowerInvariant();
        return status switch
        {
            "confirmed" => OrderStatus.Confirmed,
            "cancelled" => OrderStatus.Cancelled,
            _ => OrderStatus.Pending
        };
    }

    private async Task LoadDropdownsAsync(int? storeFilter = null)
    {
        ViewBag.PlanOptions = await BuildPlanSelectListAsync();

        var storeQuery = _context.Stores
            .Where(s => s.IsActive);

        if (storeFilter.HasValue)
        {
            storeQuery = storeQuery.Where(s => s.Id == storeFilter.Value);
        }

        var storeList = await storeQuery
            .OrderBy(s => s.Name)
            .ToListAsync();

        ViewBag.StoreOptions = storeList
            .Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = $"{s.Name} ({s.CityCode})"
            })
            .ToList();
    }

    private async Task<List<SelectListItem>> BuildPlanSelectListAsync(int? selectedPlanId = null)
    {
        var plans = await _context.Plans
            .Where(p => p.IsActive)
            .OrderBy(p => p.Name)
            .ToListAsync();

        return plans
            .Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = $"{p.Name} - {p.Price.ToString("C0", CultureInfo.GetCultureInfo("en-US"))}",
                Selected = selectedPlanId.HasValue && p.Id == selectedPlanId.Value
            })
            .ToList();
    }

    private async Task<int?> GetCurrentStoreIdAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return null;
        }

        return await _userManager.Users
            .Where(u => u.Id == userId)
            .Select(u => (int?)u.StoreId)
            .FirstOrDefaultAsync();
    }

    private async Task LoadAssignmentDataAsync(Order order)
    {
        ViewBag.AssignedEquipment = await _context.Equipment
            .Where(e => e.OrderId == order.Id)
            .ToListAsync();

        ViewBag.AvailableEquipment = await _context.Equipment
            .Where(e => e.Status == EquipmentStatus.InStock && (e.StoreId == order.StoreId || e.StoreId == null))
            .OrderBy(e => e.Name)
            .Select(e => new SelectListItem
            {
                Value = e.Id.ToString(),
                Text = $"{e.Name} - {e.SerialNumber}"
            })
            .ToListAsync();

        var technicians = await _context.TechnicianProfiles
            .Include(t => t.User)
            .Include(t => t.PrimaryStore)
            .Where(t =>
                (t.Status == TechnicianStatus.Available || t.Status == TechnicianStatus.Busy) &&
                (t.PrimaryStoreId == order.StoreId || t.PrimaryStoreId == null))
            .OrderByDescending(t => t.PrimaryStoreId == order.StoreId)
            .ThenBy(t => t.EmployeeCode)
            .Select(t => new
            {
                t.Id,
                t.EmployeeCode,
                FullName = t.User.FullName ?? t.User.Email ?? "Technician",
                StoreName = t.PrimaryStore != null ? t.PrimaryStore.Name : "Chưa gán cửa hàng",
                IsSameStore = t.PrimaryStoreId == order.StoreId,
                t.Status
            })
            .ToListAsync();

        ViewBag.TechnicianOptions = technicians
            .Select(t => new SelectListItem
            {
                Value = t.Id.ToString(),
                Text = $"{t.EmployeeCode} - {t.FullName} [{t.StoreName}] {(t.Status == TechnicianStatus.Busy ? "(Đang bận)" : string.Empty)}"
            })
            .ToList();

        ViewBag.PriorityOptions = Enum.GetValues(typeof(TechnicianTaskPriority))
            .Cast<TechnicianTaskPriority>()
            .Select(p => new SelectListItem
            {
                Value = ((int)p).ToString(),
                Text = p.ToString()
            })
            .ToList();
    }

    private void AddOrderActivity(Order order, string action, string description)
    {
        _context.OrderActivities.Add(new OrderActivity
        {
            OrderId = order.Id,
            Action = action,
            Description = description,
            CreatedBy = GetCurrentStaffName(),
            CreatedDate = DateTime.Now
        });
    }

    private string GetCurrentStaffName()
    {
        return User?.FindFirstValue(ClaimTypes.Name) ??
               User?.Identity?.Name ??
               "StoreStaff";
    }
}
