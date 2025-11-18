using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Models;
using Nexus.Data;

namespace Nexus.Web.Controllers;

public class PlansController : Controller
{
    private readonly NexusDbContext _context;

    public PlansController(NexusDbContext context)
    {
        _context = context;
    }

    // GET: Plans
    public async Task<IActionResult> Index(string category = "", ServiceType? type = null)
    {
        var query = _context.Plans
            .Include(p => p.Service)
            .Where(p => p.IsActive)
            .AsQueryable();

        // Filter by service category
        if (!string.IsNullOrEmpty(category))
        {
            query = query.Where(p => p.Service != null && p.Service.Category == category);
        }

        // Filter by service type
        if (type.HasValue)
        {
            query = query.Where(p => p.Type == type.Value);
        }

        var plans = await query
            .OrderBy(p => p.Price)
            .ToListAsync();

        // Get all categories for filter
        ViewBag.Categories = await _context.Services
            .Where(s => s.IsActive)
            .Select(s => s.Category)
            .Distinct()
            .ToListAsync();

        ViewBag.SelectedCategory = category;
        ViewBag.SelectedType = type;

        return View("~/Views/Components/Plans.cshtml", plans);
    }

    // GET: Plans/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var plan = await _context.Plans
            .Include(p => p.Service)
            .FirstOrDefaultAsync(m => m.Id == id && m.IsActive);

        if (plan == null)
        {
            return NotFound();
        }

        return View("~/Views/Components/Details.cshtml", plan);
    }

    // GET: Plans/OrderService/5
    public async Task<IActionResult> OrderService(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var plan = await _context.Plans
            .Include(p => p.Service)
            .FirstOrDefaultAsync(m => m.Id == id && m.IsActive);

        if (plan == null)
        {
            return NotFound();
        }

        ViewBag.Plan = plan;
        ViewBag.Stores = await _context.Stores.Where(s => s.IsActive).OrderBy(s => s.Name).ToListAsync();

        var input = new PlanRegistrationInput
        {
            PlanId = plan.Id,
            PreferredDate = DateTime.Today.AddDays(1)
        };

        return View("~/Views/Components/OrderService.cshtml", input);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OrderService(PlanRegistrationInput input)
    {
        var plan = await _context.Plans.FirstOrDefaultAsync(p => p.Id == input.PlanId && p.IsActive);
        if (plan == null)
        {
            ModelState.AddModelError(string.Empty, "Gói dịch vụ không hợp lệ.");
        }

        var store = await _context.Stores.FirstOrDefaultAsync(s => s.Id == input.StoreId && s.IsActive);
        if (store == null)
        {
            ModelState.AddModelError(nameof(input.StoreId), "Cửa hàng không hợp lệ.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Plan = plan;
            ViewBag.Stores = await _context.Stores.Where(s => s.IsActive).OrderBy(s => s.Name).ToListAsync();
            return View("~/Views/Components/OrderService.cshtml", input);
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
                Status = OrderStatus.Pending,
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

            var confirmation = new OrderConfirmationModel
            {
                OrderNumber = orderNumber,
                PlanName = plan.Name,
                MonthlyFee = plan.Price,
                SecurityDeposit = plan.SecurityDeposit,
                TotalAmount = order.TotalAmount,
                PreferredDate = input.PreferredDate,
                StoreName = store.Name,
                StoreAddress = store.Address
            };

            return View("~/Views/Components/Confirmation.cshtml", confirmation);
        }
        catch
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError(string.Empty, "Có lỗi xảy ra khi tạo đơn hàng. Vui lòng thử lại.");

            ViewBag.Plan = plan;
            ViewBag.Stores = await _context.Stores.Where(s => s.IsActive).OrderBy(s => s.Name).ToListAsync();
            return View("~/Views/Components/OrderService.cshtml", input);
        }
    }
}

