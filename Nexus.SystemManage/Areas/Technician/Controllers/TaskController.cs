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
        string? search,
        DateTime? fromDate,
        DateTime? toDate)
    {
        var profile = await GetCurrentProfileAsync();
        if (profile == null)
        {
            TempData["ErrorMessage"] = "Technician account has no profile assigned. Please contact administrator.";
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

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(t => t.ScheduledStart >= start);
        }

        if (toDate.HasValue)
        {
            var end = toDate.Value.Date.AddDays(1).AddTicks(-1);
            query = query.Where(t => t.ScheduledStart <= end);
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
        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

        return View("~/Areas/Technician/Views/Components/TechnicianTasks.cshtml", tasks);
    }

    [HttpGet]
    public async Task<IActionResult> TaskList(
        TechnicianTaskStatus? status,
        TechnicianTaskType? taskType,
        TechnicianTaskPriority? priority,
        string? search,
        DateTime? fromDate,
        DateTime? toDate)
    {
        return await Index(status, taskType, priority, search, fromDate, toDate);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var profile = await GetCurrentProfileAsync();
        if (profile == null)
        {
            TempData["ErrorMessage"] = "Technician account has no profile assigned. Please contact administrator.";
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
            TempData["ErrorMessage"] = "Technician account has no profile assigned. Please contact administrator.";
            return RedirectToAction(nameof(Index));
        }

        if (!await _context.Orders.AnyAsync(o => o.Id == task.OrderId))
        {
            ModelState.AddModelError("OrderId", "Invalid order.");
        }

        if (ModelState.IsValid)
        {
            task.TechnicianProfileId = profile.Id;
            task.CreatedDate = DateTime.Now;
            task.UpdatedDate = DateTime.Now;

            _context.TechnicianTasks.Add(task);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "New task has been created.";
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
            TempData["SuccessMessage"] = "Task has been updated.";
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

        var equipment = await _context.Equipment
            .Where(e => e.OrderId == task.OrderId)
            .Include(e => e.Store)
            .OrderBy(e => e.Name)
            .ToListAsync();

        var connection = await _context.Connections
            .Where(c => c.OrderId == task.OrderId)
            .OrderByDescending(c => c.CreatedDate)
            .FirstOrDefaultAsync();

        ViewBag.Equipment = equipment;
        ViewBag.Connection = connection;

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
        if (status == TechnicianTaskStatus.InProgress && !task.StartedAt.HasValue)
        {
            task.StartedAt = DateTime.Now;
        }
        if (status == TechnicianTaskStatus.Completed)
        {
            task.CompletedAt = DateTime.Now;
        }
        task.UpdatedDate = DateTime.Now;

        await ApplyOrderStatusTransitionAsync(task, status);
        await UpdateTechnicianProfileStatusAsync(task, status);

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Task #{task.Id} status has been updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateEquipmentStatus(int taskId, int equipmentId, EquipmentStatus status)
    {
        var task = await GetTaskForCurrentTechnicianAsync(taskId, includeOrder: true);
        if (task == null)
        {
            return NotFound();
        }

        var equipment = await _context.Equipment
            .FirstOrDefaultAsync(e => e.Id == equipmentId && e.OrderId == task.OrderId);

        if (equipment == null)
        {
            return NotFound();
        }

        equipment.Status = status;
        equipment.UpdatedDate = DateTime.Now;

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = $"Equipment {equipment.Name} has been updated.";
        return RedirectToAction(nameof(Details), new { id = taskId });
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

        TempData["SuccessMessage"] = "Task has been deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task UpdateTechnicianProfileStatusAsync(TechnicianTask task, TechnicianTaskStatus status)
    {
        var profile = await _context.TechnicianProfiles.FirstOrDefaultAsync(tp => tp.Id == task.TechnicianProfileId);
        if (profile == null)
        {
            return;
        }

        switch (status)
        {
            case TechnicianTaskStatus.InProgress:
                profile.Status = TechnicianStatus.Busy;
                if (!task.StartedAt.HasValue)
                {
                    task.StartedAt = DateTime.Now;
                }
                break;
            case TechnicianTaskStatus.Completed:
                profile.TotalCompletedTasks += 1;
                profile.Status = await TechnicianHasActiveTasksAsync(profile.Id, task.Id)
                    ? TechnicianStatus.Busy
                    : TechnicianStatus.Available;
                task.CompletedAt ??= DateTime.Now;
                await UpdateEquipmentStatusForOrderAsync(task.OrderId, EquipmentStatus.Installed, EquipmentStatus.Assigned, EquipmentStatus.InStock);
                break;
            case TechnicianTaskStatus.Cancelled:
            case TechnicianTaskStatus.Failed:
                profile.Status = await TechnicianHasActiveTasksAsync(profile.Id, task.Id)
                    ? TechnicianStatus.Busy
                    : TechnicianStatus.Available;
                await UpdateEquipmentStatusForOrderAsync(task.OrderId, EquipmentStatus.Returned, EquipmentStatus.Assigned);
                break;
            default:
                profile.Status = await TechnicianHasActiveTasksAsync(profile.Id, task.Id)
                    ? TechnicianStatus.Busy
                    : TechnicianStatus.Available;
                break;
        }

        profile.LastAssignedDate = DateTime.Now;
        profile.UpdatedDate = DateTime.Now;
    }

    private async Task<bool> TechnicianHasActiveTasksAsync(int profileId, int currentTaskId)
    {
        return await _context.TechnicianTasks.AnyAsync(t =>
            t.TechnicianProfileId == profileId &&
            t.Id != currentTaskId &&
            (t.Status == TechnicianTaskStatus.Pending ||
             t.Status == TechnicianTaskStatus.Scheduled ||
             t.Status == TechnicianTaskStatus.InProgress));
    }

    private async Task UpdateEquipmentStatusForOrderAsync(int orderId, EquipmentStatus targetStatus, params EquipmentStatus[] allowedSourceStatuses)
    {
        var equipments = await _context.Equipment
            .Where(e => e.OrderId == orderId)
            .ToListAsync();

        if (!equipments.Any())
        {
            return;
        }

        foreach (var equipment in equipments)
        {
            if (allowedSourceStatuses != null && allowedSourceStatuses.Length > 0 && !allowedSourceStatuses.Contains(equipment.Status))
            {
                continue;
            }

            equipment.Status = targetStatus;
            equipment.UpdatedDate = DateTime.Now;
        }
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
            Notes = $"Created from order {order.OrderNumber}",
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

        var depositAmount = Math.Min(order.SecurityDeposit, totalAmount);
        var outstanding = totalAmount - depositAmount;

        var invoice = new Invoice
        {
            InvoiceNumber = invoiceNumber,
            CustomerId = order.CustomerId,
            OrderId = order.Id,
            SubTotal = subTotal,
            TaxAmount = taxAmount,
            TotalAmount = totalAmount,
            PaidAmount = depositAmount,
            OutstandingAmount = outstanding,
            InvoiceDate = DateTime.Now,
            DueDate = DateTime.Now.AddDays(7),
            Status = outstanding <= 0 ? InvoiceStatus.Paid : InvoiceStatus.Pending,
            Notes = $"Auto-generated from order {order.OrderNumber}"
        };

        _context.Invoices.Add(invoice);

        if (depositAmount > 0)
        {
            var paymentSequence = await _context.Payments.LongCountAsync() + 1;
            var payment = new Payment
            {
                PaymentNumber = PaymentNumberGenerator.Generate(paymentSequence),
                Invoice = invoice,
                Amount = depositAmount,
                PaymentMethod = PaymentMethod.Cash,
                ReferenceNumber = $"DEPOSIT-{order.OrderNumber}",
                Notes = "Collected deposit from store/customer.",   
                PaymentDate = DateTime.Now,
                CreatedDate = DateTime.Now,
                UpdatedDate = DateTime.Now
            };

            invoice.Payments.Add(payment);
            _context.Payments.Add(payment);
        }
    }
}

