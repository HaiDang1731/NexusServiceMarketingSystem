# Areas Structure - Nexus System Manage

## 📁 Cấu trúc Areas

Project đã được tổ chức theo **ASP.NET Core Areas** để phân tách rõ ràng các chức năng theo vai trò người dùng.

## 🎯 Các Areas

### 1. **Admin Area**
**URL Pattern:** `/Admin/{Controller}/{Action}`

**Controllers:**
- `DashboardController` - Tổng quan hệ thống
- `AccountController` - Quản lý tài khoản người dùng
- `VendorController` - Quản lý nhà cung cấp
- `DeviceController` - Quản lý thiết bị
- `StoreController` - Quản lý cửa hàng
- `OrderController` - Quản lý đơn hàng

**Truy cập:** 
```
https://localhost:5001/Admin/Dashboard/Index
https://localhost:5001/Admin/Account/Index
```

---

### 2. **Technician Area**
**URL Pattern:** `/Technician/{Controller}/{Action}`

**Controllers:**
- `DashboardController` - Dashboard kỹ thuật viên
- `FeasibilityController` - Khảo sát khả thi
- `InstallationController` - Quản lý lắp đặt
- `ConnectionController` - Quản lý kết nối

**Truy cập:**
```
https://localhost:5001/Technician/Dashboard/Index
https://localhost:5001/Technician/Installation/Index
```

---

### 3. **StoreStaff Area**
**URL Pattern:** `/StoreStaff/{Controller}/{Action}`

**Controllers:**
- `DashboardController` - Dashboard nhân viên cửa hàng
- `OrderController` - Quản lý đơn hàng
- `PaymentController` - Xử lý thanh toán
- `CustomerController` - Quản lý khách hàng

**Truy cập:**
```
https://localhost:5001/StoreStaff/Dashboard/Index
https://localhost:5001/StoreStaff/Order/Index
```

---

### 4. **Accountant Area**
**URL Pattern:** `/Accountant/{Controller}/{Action}`

**Controllers:**
- `DashboardController` - Dashboard kế toán
- `BillingController` - Quản lý hóa đơn
- `InvoiceController` - Quản lý invoice
- `DiscountController` - Quản lý giảm giá
- `ReportController` - Báo cáo tài chính

**Truy cập:**
```
https://localhost:5001/Accountant/Dashboard/Index
https://localhost:5001/Accountant/Report/Revenue
```

---

## 🔧 Cách sử dụng Areas

### Tạo link trong Views:

```csharp
<!-- Link to same area -->
<a asp-area="Admin" asp-controller="Account" asp-action="Index">Users</a>

<!-- Link to different area -->
<a asp-area="Technician" asp-controller="Dashboard" asp-action="Index">Tech Dashboard</a>

<!-- Link to non-area controller -->
<a asp-area="" asp-controller="Auth" asp-action="Login">Login</a>
```

### Redirect trong Controllers:

```csharp
// Redirect to same area
return RedirectToAction("Index", "Dashboard");

// Redirect to different area
return RedirectToAction("Index", "Dashboard", new { area = "Admin" });

// Redirect to non-area
return RedirectToAction("Login", "Auth", new { area = "" });
```

---

## 🔐 Phân quyền Areas (Coming soon)

Thêm authorization cho từng Area:

```csharp
[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    // ...
}
```

---

## 📂 Cấu trúc thư mục

```
Nexus.SystemManage/
├── Areas/
│   ├── Admin/
│   │   ├── Controllers/
│   │   └── Views/
│   │       ├── Dashboard/
│   │       ├── Account/
│   │       ├── Vendor/
│   │       ├── Device/
│   │       ├── Store/
│   │       ├── Order/
│   │       ├── Shared/
│   │       ├── _ViewStart.cshtml
│   │       └── _ViewImports.cshtml
│   │
│   ├── Technician/
│   │   ├── Controllers/
│   │   └── Views/
│   │
│   ├── StoreStaff/
│   │   ├── Controllers/
│   │   └── Views/
│   │
│   └── Accountant/
│       ├── Controllers/
│       └── Views/
│
├── Controllers/ (Non-area controllers)
│   ├── AuthController.cs
│   └── HomeController.cs
│
└── Views/ (Non-area views)
    ├── Auth/
    └── Shared/
```

---

## ⚙️ Configuration

Areas được cấu hình trong `Program.cs`:

```csharp
// Area routes
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

// Default route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Auth}/{action=Login}/{id?}");
```

---

## 🎨 Best Practices

1. **Mỗi Area có _ViewImports và _ViewStart riêng**
2. **Controllers trong Area phải có attribute [Area("AreaName")]**
3. **Shared views có thể được đặt trong Views/Shared (global) hoặc Areas/{AreaName}/Views/Shared (specific)**
4. **Sử dụng asp-area trong tất cả các links để rõ ràng**

---

## 📝 Notes

- Default route redirect về `/Auth/Login`
- Mỗi Area có Dashboard riêng làm trang chủ
- Static assets (css, js, images) vẫn ở `wwwroot/` (shared cho tất cả)

