using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Nexus.Core.Models;

// Customer - Khách hàng
public class Customer
{
    public int Id { get; set; }
    
    [Required]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;
    
    [Required]
    [StringLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;
    
    [StringLength(100)]
    public string Email { get; set; } = string.Empty;
    
    [Required]
    [StringLength(500)]
    public string Address { get; set; } = string.Empty;
    
    [StringLength(20)]
    public string NationalId { get; set; } = string.Empty;
    
    public DateTime DateOfBirth { get; set; }
    
    [StringLength(50)]
    public string Gender { get; set; } = string.Empty;
    
    [StringLength(100)]
    public string Occupation { get; set; } = string.Empty;
    
    public bool IsActive { get; set; } = true;
    
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public DateTime UpdatedDate { get; set; } = DateTime.Now;
    
    // Navigation properties
    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
    public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}

// Order - Đơn hàng
public class Order
{
    public int Id { get; set; }
    
    [Required]
    [StringLength(11)]
    public string OrderNumber { get; set; } = string.Empty; // D0000000001
    
    public int CustomerId { get; set; }
    public int PlansId { get; set; }
    public int StoreId { get; set; }
    public string? TechnicianId { get; set; }
    
    [Required]
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    
    [StringLength(500)]
    public string InstallationAddress { get; set; } = string.Empty;
    
    [StringLength(1000)]
    public string Notes { get; set; } = string.Empty;
    
    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAmount { get; set; }
    
    [Column(TypeName = "decimal(18,2)")]
    public decimal SecurityDeposit { get; set; }
    
    [StringLength(1000)]
    public string? CancellationReason { get; set; }
    
    public DateTime OrderDate { get; set; } = DateTime.Now;
    public DateTime? InstallationDate { get; set; }
    public DateTime? ActivationDate { get; set; }
    
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public DateTime UpdatedDate { get; set; } = DateTime.Now;
    
    // Navigation properties
    public virtual Customer Customer { get; set; } = null!;
    public virtual Plans Plans { get; set; } = null!;
    public virtual Store Store { get; set; } = null!;
    public virtual ApplicationUser? Technician { get; set; }
    public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
    public virtual ICollection<Connections> Connections { get; set; } = new List<Connections>();
    public virtual ICollection<TechnicianTask> TechnicianTasks { get; set; } = new List<TechnicianTask>();
    public virtual ICollection<OrderActivity> Activities { get; set; } = new List<OrderActivity>();
}

// Invoice - Hóa đơn
public class Invoice
{
    public int Id { get; set; }
    
    [Required]
    [StringLength(20)]
    public string InvoiceNumber { get; set; } = string.Empty;
    
    public int CustomerId { get; set; }
    public int OrderId { get; set; }
    
    [Column(TypeName = "decimal(18,2)")]
    public decimal SubTotal { get; set; }
    
    [Column(TypeName = "decimal(18,2)")]
    public decimal TaxAmount { get; set; } // 12.24%
    
    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAmount { get; set; }
    
    [Column(TypeName = "decimal(18,2)")]
    public decimal PaidAmount { get; set; }
    
    [Column(TypeName = "decimal(18,2)")]
    public decimal OutstandingAmount { get; set; }
    
    public DateTime InvoiceDate { get; set; } = DateTime.Now;
    public DateTime DueDate { get; set; }
    
    [Required]
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Pending;
    
    [StringLength(1000)]
    public string Notes { get; set; } = string.Empty;
    
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public DateTime UpdatedDate { get; set; } = DateTime.Now;
    
    // Navigation properties
    public virtual Customer Customer { get; set; } = null!;
    public virtual Order Order { get; set; } = null!;
    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

// Payment - Thanh toán
public class Payment
{
    public int Id { get; set; }
    
    [Required]
    [StringLength(20)]
    public string PaymentNumber { get; set; } = string.Empty;
    
    public int InvoiceId { get; set; }
    
    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }
    
    [Required]
    public PaymentMethod PaymentMethod { get; set; }
    
    [StringLength(100)]
    public string ReferenceNumber { get; set; } = string.Empty;
    
    [StringLength(1000)]
    public string Notes { get; set; } = string.Empty;
    
    public DateTime PaymentDate { get; set; } = DateTime.Now;
    
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public DateTime UpdatedDate { get; set; } = DateTime.Now;
    
    // Navigation properties
    public virtual Invoice Invoice { get; set; } = null!;
}

// Feedback - Phản hồi khách hàng
public class Feedback
{
    public int Id { get; set; }
    
    public int CustomerId { get; set; }
    public int? OrderId { get; set; }
    
    [Required]
    [StringLength(1000)]
    public string Content { get; set; } = string.Empty;
    
    [Required]
    public FeedbackType Type { get; set; }
    
    [Required]
    public FeedbackPriority Priority { get; set; } = FeedbackPriority.Normal;
    
    [Required]
    public FeedbackStatus Status { get; set; } = FeedbackStatus.Open;
    
    [StringLength(1000)]
    public string Response { get; set; } = string.Empty;
    
    public int? AssignedToId { get; set; } // Employee ID
    
    public DateTime CreatedDate { get; set; } = DateTime.Now;
    public DateTime UpdatedDate { get; set; } = DateTime.Now;
    
    // Navigation properties
    public virtual Customer Customer { get; set; } = null!;
    public virtual Order? Order { get; set; }
    public virtual ApplicationUser? AssignedTo { get; set; }
}

// Enums
public enum OrderStatus
{
    Pending = 1,        // Chờ xử lý
    Confirmed = 2,      // Đã tiếp nhận
    Installation = 3,   // Đang lắp đặt
    Activated = 4,      // Đã kích hoạt
    Suspended = 5,      // Tạm ngưng
    Cancelled = 6,      // Đã hủy
    Completed = 7       // Hoàn thành
}

public enum InvoiceStatus
{
    Pending = 1,       // Chờ thanh toán
    Paid = 2,          // Đã thanh toán
    Overdue = 3,       // Quá hạn
    Cancelled = 4      // Đã hủy
}

public enum PaymentMethod
{
    Cash = 1,          // Tiền mặt
    BankTransfer = 2,  // Chuyển khoản
    CreditCard = 3,    // Thẻ tín dụng
    Check = 4          // Séc
}

public enum FeedbackType
{
    Complaint = 1,    // Khiếu nại
    Suggestion = 2,   // Góp ý
    Technical = 3,    // Kỹ thuật
    Billing = 4,      // Hóa đơn
    General = 5       // Chung
}

public enum FeedbackPriority
{
    Low = 1,          // Thấp
    Normal = 2,       // Bình thường
    High = 3,         // Cao
    Critical = 4      // Khẩn cấp
}

public enum FeedbackStatus
{
    Open = 1,         // Mở
    InProgress = 2,   // Đang xử lý
    Resolved = 3,     // Đã giải quyết
    Closed = 4        // Đã đóng
}

public class PlanRegistrationInput
{
    [Required]
    public int PlanId { get; set; }

    [Required]
    [StringLength(100)]
    public string CustomerName { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string NationalId { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Address { get; set; } = string.Empty;

    [Required]
    public int StoreId { get; set; }

    [DataType(DataType.Date)]
    public DateTime PreferredDate { get; set; } = DateTime.Today.AddDays(1);

    [StringLength(1000)]
    public string Notes { get; set; } = string.Empty;
}

public class OrderLookupInput
{
    [StringLength(20)]
    public string? OrderNumber { get; set; }

    [StringLength(16)]
    public string? ConnectionId { get; set; }

    [StringLength(100)]
    public string? CustomerName { get; set; }

    public ServiceType? ServiceType { get; set; }

    [DataType(DataType.Date)]
    public DateTime? RegistrationDate { get; set; }

    [StringLength(100)]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string? Email { get; set; }

    [StringLength(20)]
    public string? Phone { get; set; }
}

public class OrderActivity
{
    public int Id { get; set; }

    [Required]
    public int OrderId { get; set; }

    [Required]
    [StringLength(100)]
    public string Action { get; set; } = string.Empty;

    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [StringLength(150)]
    public string CreatedBy { get; set; } = string.Empty;

    public DateTime CreatedDate { get; set; } = DateTime.Now;

    // Navigation
    public virtual Order Order { get; set; } = null!;
}

public class OrderConfirmationModel
{
    public string OrderNumber { get; set; } = string.Empty;
    public string PlanName { get; set; } = string.Empty;
    public decimal MonthlyFee { get; set; }
    public decimal SecurityDeposit { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime PreferredDate { get; set; }
    public string StoreName { get; set; } = string.Empty;
    public string StoreAddress { get; set; } = string.Empty;
}

public static class OrderNumberGenerator
{
    /// <summary>
    /// Sinh mã đơn hàng theo chuẩn 11 ký tự (D/T/B + 10 chữ số).
    /// </summary>
    /// <param name="serviceType">Loại dịch vụ của đơn</param>
    /// <param name="sequenceNumber">Số thứ tự tăng dần lấy từ DB (ví dụ tổng số đơn + 1)</param>
    public static string Generate(ServiceType serviceType, long sequenceNumber)
    {
        if (sequenceNumber < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sequenceNumber));
        }

        var prefix = serviceType switch
        {
            ServiceType.DialUp => "D",
            ServiceType.Broadband => "B",
            ServiceType.Landline => "T",
            _ => "X"
        };

        return $"{prefix}{sequenceNumber.ToString().PadLeft(10, '0')}";
    }
}

public static class ConnectionIdGenerator
{
    /// <summary>
    /// Sinh mã tài khoản 16 ký tự: 1 ký tự loại dịch vụ + 3 ký tự mã thành phố + 12 chữ số.
    /// </summary>
    public static string Generate(ServiceType serviceType, string cityCode, long sequenceNumber)
    {
        if (sequenceNumber < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sequenceNumber));
        }

        var prefix = serviceType switch
        {
            ServiceType.DialUp => "D",
            ServiceType.Broadband => "B",
            ServiceType.Landline => "T",
            _ => "X"
        };

        var normalizedCity = NormalizeCityCode(cityCode);
        var numberPart = sequenceNumber.ToString().PadLeft(12, '0');

        return $"{prefix}{normalizedCity}{numberPart}";
    }

    private static string NormalizeCityCode(string cityCode)
    {
        if (string.IsNullOrWhiteSpace(cityCode))
        {
            return "XXX";
        }

        var cleaned = new string(cityCode
            .Trim()
            .ToUpperInvariant()
            .Where(char.IsLetterOrDigit)
            .ToArray());

        if (cleaned.Length >= 3)
        {
            return cleaned[..3];
        }

        return cleaned.PadRight(3, 'X');
    }
}

public static class InvoiceNumberGenerator
{
    public static string Generate(long sequenceNumber)
    {
        if (sequenceNumber < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sequenceNumber));
        }

        return $"INV{sequenceNumber.ToString().PadLeft(8, '0')}";
    }
}

public static class PaymentNumberGenerator
{
    public static string Generate(long sequenceNumber)
    {
        if (sequenceNumber < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sequenceNumber));
        }

        return $"PAY{sequenceNumber.ToString().PadLeft(8, '0')}";
    }
}
