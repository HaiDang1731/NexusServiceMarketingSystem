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
    Approved = 2,       // Đã duyệt
    Installation = 3,   // Đang lắp đặt
    Activated = 4,      // Đã kích hoạt
    Suspended = 5,      // Tạm ngưng
    Terminated = 6,     // Đã hủy
    Completed = 7      // Hoàn thành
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
