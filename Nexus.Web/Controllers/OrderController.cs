using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;

namespace Nexus.Web.Controllers;

public class OrderController : Controller
{
    private readonly NexusDbContext _context;
    private readonly ILogger<OrderController> _logger;

    public OrderController(NexusDbContext context, ILogger<OrderController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult TrackOrder()
    {
        var model = new OrderLookupInput();

        if (TempData.TryGetValue("PrefillOrderNumber", out var orderNumberObj))
        {
            model.OrderNumber = orderNumberObj?.ToString();
        }

        if (TempData.TryGetValue("PrefillPhone", out var phoneObj))
        {
            model.Phone = phoneObj?.ToString();
        }

        if (TempData.TryGetValue("PrefillEmail", out var emailObj))
        {
            model.Email = emailObj?.ToString();
        }

        ViewBag.Results = Array.Empty<Order>();
        ViewBag.HasSearched = false;
        return View("~/Views/Components/TrackOrder.cshtml", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TrackOrder(OrderLookupInput input)
    {
        if (!HasLookupCriteria(input))
        {
            ModelState.AddModelError(string.Empty, "Please enter at least one search criteria.");
            return View("~/Views/Components/TrackOrder.cshtml", input);
        }

        var query = _context.Orders
            .Include(o => o.Customer)
            .Include(o => o.Plans)
            .Include(o => o.Store)
            .Include(o => o.Connections)
            .Include(o => o.Invoices)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(input.OrderNumber))
        {
            var orderNumber = input.OrderNumber.Trim();
            query = query.Where(o => o.OrderNumber == orderNumber);
        }

        if (!string.IsNullOrWhiteSpace(input.ConnectionId))
        {
            var connectionId = input.ConnectionId.Trim();
            query = query.Where(o => o.Connections.Any(c => c.ConnectionId == connectionId));
        }

        if (!string.IsNullOrWhiteSpace(input.CustomerName))
        {
            var customerName = input.CustomerName.Trim();
            query = query.Where(o => EF.Functions.Like(o.Customer.FullName, $"%{customerName}%"));
        }

        if (!string.IsNullOrWhiteSpace(input.Phone))
        {
            var phone = input.Phone.Trim();
            query = query.Where(o => o.Customer.PhoneNumber == phone);
        }

        if (!string.IsNullOrWhiteSpace(input.Email))
        {
            var email = input.Email.Trim();
            query = query.Where(o => o.Customer.Email != null && o.Customer.Email.Trim() == email);
        }

        if (input.ServiceType.HasValue)
        {
            var serviceType = input.ServiceType.Value;
            query = query.Where(o => o.Plans.Type == serviceType);
        }

        if (input.RegistrationDate.HasValue)
        {
            var targetDate = input.RegistrationDate.Value.Date;
            query = query.Where(o => o.OrderDate.Date == targetDate);
        }

        var results = await query
            .OrderByDescending(o => o.OrderDate)
            .Take(25)
            .ToListAsync();

        if (!results.Any())
        {
            ModelState.AddModelError(string.Empty, "No matching order or connection found.");
        }

        ViewBag.Results = results;
        ViewBag.HasSearched = true;
        return View("~/Views/Components/TrackOrder.cshtml", input);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelOrder(int id, string? email, string? phone)
    {
        var order = await _context.Orders
            .Include(o => o.Customer)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
        {
            TempData["Error"] = "Order not found.";
            return RedirectToAction(nameof(TrackOrder));
        }

        var lookup = new OrderLookupInput
        {
            OrderNumber = order.OrderNumber,
            Email = email,
            Phone = phone
        };

        if (!MatchesContact(order, lookup))
        {
            TempData["Error"] = "Verification information does not match.";
            return RedirectToAction(nameof(TrackOrder));
        }

        if (order.Status == OrderStatus.Cancelled)
        {
            TempData["Success"] = "Order is already in the cancelled status.";
            return RedirectToAction(nameof(TrackOrder));
        }

        if (order.Status != OrderStatus.Pending && order.Status != OrderStatus.Confirmed)
        {
            TempData["Error"] = "Order cannot be cancelled in the current status.";
            return RedirectToAction(nameof(TrackOrder));
        }

        order.Status = OrderStatus.Cancelled;
        order.CancellationReason = "Customer requested cancellation";
        order.UpdatedDate = DateTime.Now;

        await _context.SaveChangesAsync();
        TempData["PrefillOrderNumber"] = order.OrderNumber;
        if (!string.IsNullOrWhiteSpace(email))
        {
            TempData["PrefillEmail"] = email;
        }

        if (!string.IsNullOrWhiteSpace(phone))
        {
            TempData["PrefillPhone"] = phone;
        }
        TempData["Success"] = "Order has been cancelled as requested. We will contact you to confirm.";
        return RedirectToAction(nameof(TrackOrder));
    }

    private static bool MatchesContact(Order order, OrderLookupInput input)
    {
        var emailMatches = !string.IsNullOrWhiteSpace(input.Email)
                           && !string.IsNullOrWhiteSpace(order.Customer.Email)
                           && string.Equals(order.Customer.Email.Trim(), input.Email.Trim(), StringComparison.OrdinalIgnoreCase);

        var phoneMatches = !string.IsNullOrWhiteSpace(input.Phone)
                           && string.Equals(order.Customer.PhoneNumber.Trim(), input.Phone.Trim(), StringComparison.OrdinalIgnoreCase);

        return emailMatches || phoneMatches;
    }

    private static bool HasLookupCriteria(OrderLookupInput input)
    {
        return !string.IsNullOrWhiteSpace(input.OrderNumber)
               || !string.IsNullOrWhiteSpace(input.ConnectionId)
               || !string.IsNullOrWhiteSpace(input.CustomerName)
               || !string.IsNullOrWhiteSpace(input.Email)
               || !string.IsNullOrWhiteSpace(input.Phone)
               || input.ServiceType.HasValue
               || input.RegistrationDate.HasValue;
    }
}

