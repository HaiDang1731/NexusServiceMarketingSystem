using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;

namespace Nexus.SystemManage.Areas.StoreStaff.Controllers;

[Area("StoreStaff")]
[Authorize(Roles = "StoreStaff")]
public class OrderController : Controller
{
    private readonly NexusDbContext _context;
    private readonly ILogger<OrderController> _logger;

    public OrderController(NexusDbContext context, ILogger<OrderController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public IActionResult Index()
    {
        return RedirectToAction(nameof(OrderList));
    }

    public async Task<IActionResult> OrderList(string status = "pending")
    {
        var parsedStatus = ParseStatus(status) ?? OrderStatus.Pending;

        var query = _context.Orders
            .Include(o => o.Customer)
            .Include(o => o.Plans)
                .ThenInclude(p => p.Service)
            .Include(o => o.Store)
            .AsQueryable();

        if (parsedStatus == OrderStatus.Cancelled)
        {
            query = query.Where(o => o.Status == OrderStatus.Cancelled);
        }
        else if (parsedStatus == OrderStatus.Confirmed)
        {
            query = query.Where(o => o.Status == OrderStatus.Confirmed);
        }
        else
        {
            query = query.Where(o => o.Status == OrderStatus.Pending);
        }

        var orders = await query
            .OrderByDescending(o => o.CreatedDate)
            .ToListAsync();

        var counts = await _context.Orders
            .Where(o => o.Status == OrderStatus.Pending
                        || o.Status == OrderStatus.Confirmed
                        || o.Status == OrderStatus.Cancelled)
            .GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        ViewBag.StatusCounts = counts.ToDictionary(k => k.Status, v => v.Count);
        ViewBag.SelectedStatus = parsedStatus;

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
        return View("~/Areas/StoreStaff/Views/Components/OrderReview.cshtml", order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDetails(int id, string installationAddress, DateTime? installationDate, string? notes)
    {
        var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == id);
        if (order == null)
        {
            return NotFound();
        }

        order.InstallationAddress = installationAddress?.Trim() ?? order.InstallationAddress;
        order.InstallationDate = installationDate;
        order.Notes = notes?.Trim() ?? string.Empty;
        order.UpdatedDate = DateTime.Now;

        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã cập nhật thông tin đơn hàng.";
        return RedirectToAction(nameof(Review), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int id)
    {
        var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == id);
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

        var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == id);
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

        var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == id);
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

        foreach (var equipment in equipments)
        {
            if (equipment.Status != EquipmentStatus.InStock && equipment.Status != EquipmentStatus.Assigned)
            {
                continue;
            }

            equipment.OrderId = id;
            equipment.Status = EquipmentStatus.Assigned;
            equipment.UpdatedDate = DateTime.Now;
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã cập nhật danh sách thiết bị cho đơn.";
        return RedirectToAction(nameof(Review), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignTechnician(int id, int technicianProfileId, DateTime? scheduledStart, TechnicianTaskPriority priority, string? notes)
    {
        var order = await _context.Orders
            .Include(o => o.Customer)
            .Include(o => o.TechnicianTasks)
            .FirstOrDefaultAsync(o => o.Id == id);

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

        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã gán kỹ thuật viên cho đơn hàng.";
        return RedirectToAction(nameof(Review), new { id });
    }

    public async Task<IActionResult> Create()
    {
        await LoadDropdownsAsync();
        var model = new PlanRegistrationInput
        {
            PreferredDate = DateTime.Today.AddDays(1)
        };

        return View("~/Areas/StoreStaff/Views/Components/OrderCreate.cshtml", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PlanRegistrationInput input)
    {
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

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync();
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
            await transaction.CommitAsync();

            TempData["Success"] = $"Đã tạo đơn hàng {orderNumber}.";
            return RedirectToAction(nameof(OrderList));
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Lỗi khi tạo đơn hàng trực tiếp.");
            ModelState.AddModelError(string.Empty, "Có lỗi xảy ra, vui lòng thử lại.");
            await LoadDropdownsAsync();
            return View("~/Areas/StoreStaff/Views/Components/OrderCreate.cshtml", input);
        }
    }

    private async Task<Order?> GetOrderDetailsAsync(int id)
    {
        return await _context.Orders
            .Include(o => o.Customer)
            .Include(o => o.Plans)
                .ThenInclude(p => p.Service)
            .Include(o => o.Store)
            .Include(o => o.Technician)
            .Include(o => o.TechnicianTasks)
            .FirstOrDefaultAsync(o => o.Id == id);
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

    private async Task LoadDropdownsAsync()
    {
        ViewBag.PlanOptions = await _context.Plans
            .Where(p => p.IsActive)
            .OrderBy(p => p.Name)
            .Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = $"{p.Name} - {p.Price.ToString("N0")}đ"
            })
            .ToListAsync();

        ViewBag.StoreOptions = await _context.Stores
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = $"{s.Name} ({s.CityCode})"
            })
            .ToListAsync();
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

        ViewBag.TechnicianOptions = await _context.TechnicianProfiles
            .Include(t => t.User)
            .Where(t => t.Status == TechnicianStatus.Available && (t.PrimaryStoreId == order.StoreId || t.PrimaryStoreId == null))
            .OrderBy(t => t.EmployeeCode)
            .Select(t => new SelectListItem
            {
                Value = t.Id.ToString(),
                Text = $"{t.EmployeeCode} - {t.User.FullName}"
            })
            .ToListAsync();

        ViewBag.PriorityOptions = Enum.GetValues(typeof(TechnicianTaskPriority))
            .Cast<TechnicianTaskPriority>()
            .Select(p => new SelectListItem
            {
                Value = ((int)p).ToString(),
                Text = p.ToString()
            })
            .ToList();
    }
}
