using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;

namespace Nexus.SystemManage.Areas.Technician.Controllers;

[Area("Technician")]
[Authorize(Roles = "Technician")]
public class TaskController : Controller
{
    private const decimal ServiceTaxRate = 0.1224m;
    private readonly NexusDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public TaskController(NexusDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        TechnicianTaskStatus? status,
        TechnicianTaskType? taskType,
        TechnicianTaskPriority? priority,
        string? search)
    {
        var profile = await GetCurrentProfileAsync();
        if (profile == null)
        {
            TempData["ErrorMessage"] = "Tài khoản kỹ thuật chưa được gán hồ sơ. Vui lòng liên hệ quản trị viên.";
            return View("~/Areas/Technician/Views/Components/TechnicianProfileRequired.cshtml");
        }

        var query = _context.TechnicianTasks
            .Include(t => t.Order)
                .ThenInclude(o => o.Customer)
            .Include(t => t.Order)
                .ThenInclude(o => o.Plans)
            .Where(t => t.TechnicianProfileId == profile.Id)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        if (taskType.HasValue)
        {
            query = query.Where(t => t.TaskType == taskType.Value);
        }

        if (priority.HasValue)
        {
            query = query.Where(t => t.Priority == priority.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim().ToLower();
            query = query.Where(t =>
                (t.Order.OrderNumber != null && t.Order.OrderNumber.ToLower().Contains(keyword)) ||
                (t.Order.Customer.FullName != null && t.Order.Customer.FullName.ToLower().Contains(keyword)) ||
                (t.Location != null && t.Location.ToLower().Contains(keyword)));
        }

        var tasks = await query
            .OrderByDescending(t => t.ScheduledStart)
            .ToListAsync();

        var statusCounts = await _context.TechnicianTasks
            .Where(t => t.TechnicianProfileId == profile.Id)
            .GroupBy(t => t.Status)
            .ToDictionaryAsync(g => g.Key, g => g.Count());

        ViewBag.StatusCounts = statusCounts;
        ViewBag.SelectedStatus = status;
        ViewBag.SelectedTaskType = taskType;
        ViewBag.SelectedPriority = priority;
        ViewBag.SearchKeyword = search;

        return View("~/Areas/Technician/Views/Components/TechnicianTasks.cshtml", tasks);
    }

    [HttpGet]
    public async Task<IActionResult> TaskList(
        TechnicianTaskStatus? status,
        TechnicianTaskType? taskType,
        TechnicianTaskPriority? priority,
        string? search)
    {
        return await Index(status, taskType, priority, search);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var profile = await GetCurrentProfileAsync();
        if (profile == null)
        {
            TempData["ErrorMessage"] = "Tài khoản kỹ thuật chưa được gán hồ sơ. Vui lòng liên hệ quản trị viên.";
            return RedirectToAction(nameof(Index));
        }

        var task = new TechnicianTask
        {
            ScheduledStart = DateTime.Now,
            ScheduledEnd = DateTime.Now.AddHours(2),
            Status = TechnicianTaskStatus.Scheduled,
            Priority = TechnicianTaskPriority.Normal
        };

        await PopulateDropdownsAsync(task);
        return View("~/Areas/Technician/Views/Components/TechnicianTaskForm.cshtml", task);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("OrderId,TaskType,Status,Priority,ScheduledStart,ScheduledEnd,Location,CustomerContact,Notes,RequiredEquipment")] TechnicianTask task)
    {
        var profile = await GetCurrentProfileAsync();
        if (profile == null)
        {
            TempData["ErrorMessage"] = "Tài khoản kỹ thuật chưa được gán hồ sơ. Vui lòng liên hệ quản trị viên.";
            return RedirectToAction(nameof(Index));
        }

        if (!await _context.Orders.AnyAsync(o => o.Id == task.OrderId))
        {
            ModelState.AddModelError("OrderId", "Đơn hàng không hợp lệ.");
        }

        if (ModelState.IsValid)
        {
            task.TechnicianProfileId = profile.Id;
            task.CreatedDate = DateTime.Now;
            task.UpdatedDate = DateTime.Now;

            _context.TechnicianTasks.Add(task);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Đã tạo công việc mới.";
            return RedirectToAction(nameof(Index));
        }

        await PopulateDropdownsAsync(task);
        return View("~/Areas/Technician/Views/Components/TechnicianTaskForm.cshtml", task);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var task = await GetTaskForCurrentTechnicianAsync(id);
        if (task == null)
        {
            return NotFound();
        }

        await PopulateDropdownsAsync(task);
        return View("~/Areas/Technician/Views/Components/TechnicianTaskForm.cshtml", task);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,OrderId,TaskType,Status,Priority,ScheduledStart,ScheduledEnd,Location,CustomerContact,Notes,RequiredEquipment")] TechnicianTask task)
    {
        var existing = await GetTaskForCurrentTechnicianAsync(id);
        if (existing == null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            existing.OrderId = task.OrderId;
            existing.TaskType = task.TaskType;
            existing.Status = task.Status;
            existing.Priority = task.Priority;
            existing.ScheduledStart = task.ScheduledStart;
            existing.ScheduledEnd = task.ScheduledEnd;
            existing.Location = task.Location;
            existing.CustomerContact = task.CustomerContact;
            existing.Notes = task.Notes;
            existing.RequiredEquipment = task.RequiredEquipment;
            existing.UpdatedDate = DateTime.Now;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Đã cập nhật công việc.";
            return RedirectToAction(nameof(Index));
        }

        await PopulateDropdownsAsync(task);
        return View("~/Areas/Technician/Views/Components/TechnicianTaskForm.cshtml", task);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var task = await _context.TechnicianTasks
            .Include(t => t.Order)
                .ThenInclude(o => o.Customer)
            .Include(t => t.Order)
                .ThenInclude(o => o.Plans)
            .Include(t => t.Technician)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (task == null)
        {
            return NotFound();
        }

        var profile = await GetCurrentProfileAsync();
        if (profile == null || task.TechnicianProfileId != profile.Id)
        {
            return Forbid();
        }

        return View("~/Areas/Technician/Views/Components/TechnicianTaskDetails.cshtml", task);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, TechnicianTaskStatus status, string? inlineNotes)
    {
        var task = await GetTaskForCurrentTechnicianAsync(id, includeOrder: true);
        if (task == null)
        {
            return NotFound();
        }

        task.Status = status;
        if (!string.IsNullOrWhiteSpace(inlineNotes))
        {
            task.Notes = inlineNotes;
        }
        task.UpdatedDate = DateTime.Now;

        await ApplyOrderStatusTransitionAsync(task, status);

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Đã cập nhật trạng thái công việc #{task.Id}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var task = await GetTaskForCurrentTechnicianAsync(id);
        if (task == null)
        {
            return NotFound();
        }

        _context.TechnicianTasks.Remove(task);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Đã xóa công việc.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<TechnicianProfile?> GetCurrentProfileAsync()
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return null;
        }

        return await _context.TechnicianProfiles
            .Include(tp => tp.PrimaryStore)
            .FirstOrDefaultAsync(tp => tp.UserId == userId);
    }

    private async Task<TechnicianTask?> GetTaskForCurrentTechnicianAsync(int id, bool includeOrder = false)
    {
        var profile = await GetCurrentProfileAsync();
        if (profile == null)
        {
            return null;
        }
        var query = _context.TechnicianTasks.AsQueryable();
        if (includeOrder)
        {
            query = query
                .Include(t => t.Order)
                    .ThenInclude(o => o.Customer)
                .Include(t => t.Order)
                    .ThenInclude(o => o.Plans)
                .Include(t => t.Order)
                    .ThenInclude(o => o.Store);
        }

        return await query.FirstOrDefaultAsync(t => t.Id == id && t.TechnicianProfileId == profile.Id);
    }

    private async Task PopulateDropdownsAsync(TechnicianTask task)
    {
        ViewBag.Orders = await _context.Orders
            .Include(o => o.Customer)
            .OrderByDescending(o => o.CreatedDate)
            .Take(50)
            .Select(o => new SelectListItem
            {
                Value = o.Id.ToString(),
                Text = $"{o.OrderNumber} - {o.Customer.FullName}",
                Selected = o.Id == task.OrderId
            })
            .ToListAsync();

        ViewBag.TaskTypes = new SelectList(Enum.GetValues(typeof(TechnicianTaskType))
            .Cast<TechnicianTaskType>()
            .Select(v => new { Id = (int)v, Name = v.ToString() }),
            "Id", "Name", (int)task.TaskType);

        ViewBag.Priorities = new SelectList(Enum.GetValues(typeof(TechnicianTaskPriority))
            .Cast<TechnicianTaskPriority>()
            .Select(v => new { Id = (int)v, Name = v.ToString() }),
            "Id", "Name", (int)task.Priority);

        ViewBag.Statuses = new SelectList(Enum.GetValues(typeof(TechnicianTaskStatus))
            .Cast<TechnicianTaskStatus>()
            .Select(v => new { Id = (int)v, Name = v.ToString() }),
            "Id", "Name", (int)task.Status);
    }

    private async Task ApplyOrderStatusTransitionAsync(TechnicianTask task, TechnicianTaskStatus taskStatus)
    {
        var order = task.Order;
        if (order == null)
        {
            return;
        }

        switch (taskStatus)
        {
            case TechnicianTaskStatus.Pending:
            case TechnicianTaskStatus.Scheduled:
                if (order.Status != OrderStatus.Installation && order.Status != OrderStatus.Activated)
                {
                    order.Status = OrderStatus.Confirmed;
                    order.UpdatedDate = DateTime.Now;
                }
                break;
            case TechnicianTaskStatus.InProgress:
                order.Status = OrderStatus.Installation;
                if (!order.InstallationDate.HasValue)
                {
                    order.InstallationDate = DateTime.Now;
                }
                order.UpdatedDate = DateTime.Now;
                break;
            case TechnicianTaskStatus.Completed:
                order.Status = OrderStatus.Activated;
                order.ActivationDate = DateTime.Now;
                order.UpdatedDate = DateTime.Now;
                await EnsureConnectionAsync(order);
                await EnsureInvoiceAsync(order);
                break;
            case TechnicianTaskStatus.Cancelled:
            case TechnicianTaskStatus.Failed:
                order.Status = OrderStatus.Suspended;
                order.UpdatedDate = DateTime.Now;
                break;
        }
    }

    private async Task EnsureConnectionAsync(Order order)
    {
        if (await _context.Connections.AnyAsync(c => c.OrderId == order.Id))
        {
            return;
        }

        if (string.IsNullOrEmpty(order.TechnicianId))
        {
            return;
        }

        if (order.Store == null)
        {
            await _context.Entry(order).Reference(o => o.Store).LoadAsync();
        }

        if (order.Plans == null)
        {
            await _context.Entry(order).Reference(o => o.Plans).LoadAsync();
        }

        if (order.Customer == null)
        {
            await _context.Entry(order).Reference(o => o.Customer).LoadAsync();
        }

        if (order.Plans == null || order.Customer == null)
        {
            return;
        }

        var cityCode = order.Store?.CityCode ?? "XXX";
        var sequence = await _context.Connections.LongCountAsync() + 1;
        var connectionId = ConnectionIdGenerator.Generate(order.Plans.Type, cityCode, sequence);

        var connection = new Connections
        {
            ServiceName = order.Plans.Name,
            ServiceType = order.Plans.Type,
            ConnectionId = connectionId,
            Username = order.Customer.PhoneNumber ?? order.Customer.Email ?? string.Empty,
            PhoneNumber = order.Customer.PhoneNumber ?? string.Empty,
            MonthlyFee = order.Plans.Price,
            Status = ConnectionStatus.Active,
            StartDate = DateTime.Now,
            Notes = $"Tạo từ đơn {order.OrderNumber}",
            UserId = order.TechnicianId,
            OrderId = order.Id,
            CreatedDate = DateTime.Now,
            UpdatedDate = DateTime.Now
        };

        _context.Connections.Add(connection);
    }

    private async Task EnsureInvoiceAsync(Order order)
    {
        if (await _context.Invoices.AnyAsync(i => i.OrderId == order.Id))
        {
            return;
        }

        if (order.Plans == null)
        {
            await _context.Entry(order).Reference(o => o.Plans).LoadAsync();
        }

        if (order.Customer == null)
        {
            await _context.Entry(order).Reference(o => o.Customer).LoadAsync();
        }

        if (order.Plans == null)
        {
            return;
        }

        var equipmentTotal = await _context.Equipment
            .Where(e => e.OrderId == order.Id)
            .SumAsync(e => (decimal?)e.Price) ?? 0m;

        var subTotal = order.Plans.Price + equipmentTotal;
        var taxAmount = Math.Round(subTotal * ServiceTaxRate, 2, MidpointRounding.AwayFromZero);
        var totalAmount = subTotal + taxAmount;

        var invoiceNumber = InvoiceNumberGenerator.Generate(await _context.Invoices.LongCountAsync() + 1);

        var invoice = new Invoice
        {
            InvoiceNumber = invoiceNumber,
            CustomerId = order.CustomerId,
            OrderId = order.Id,
            SubTotal = subTotal,
            TaxAmount = taxAmount,
            TotalAmount = totalAmount,
            PaidAmount = 0,
            OutstandingAmount = totalAmount,
            InvoiceDate = DateTime.Now,
            DueDate = DateTime.Now.AddDays(7),
            Status = InvoiceStatus.Pending,
            Notes = $"Tạo tự động từ đơn {order.OrderNumber}"
        };

        _context.Invoices.Add(invoice);
    }
}

