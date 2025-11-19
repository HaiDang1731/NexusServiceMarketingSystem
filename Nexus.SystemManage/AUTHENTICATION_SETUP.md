# 🔐 Authentication & Authorization Setup - Complete

## ✅ Đã hoàn thành tất cả setup!

### 📦 **1. Packages đã cài đặt:**
- ✅ `Microsoft.AspNetCore.Identity.EntityFrameworkCore` (v9.0.10)
- ✅ `Microsoft.Extensions.Identity.Stores` (v9.0.10)

---

### 🏗️ **2. Models:**

#### **ApplicationUser** (thay thế Account)
```csharp
public class ApplicationUser : IdentityUser
{
    public string? FullName { get; set; }
    public string? Image { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? LastLoginDate { get; set; }
    // + Navigation properties
}
```

---

### 🗄️ **3. Database Context:**
- ✅ `NexusDbContext` kế thừa từ `IdentityDbContext<ApplicationUser>`
- ✅ `Order` và `Connections` đã được cập nhật để dùng `ApplicationUser` thay vì `Account`
- ✅ Foreign Key: `AccountId` → `UserId` (string)

---

### ⚙️ **4. Program.cs Configuration:**

#### **Identity Services:**
```csharp
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Password: tối thiểu 6 ký tự, có chữ hoa, chữ thường, số
    // Lockout: 5 lần thất bại → khóa 5 phút
    // Email: phải unique
})
.AddEntityFrameworkStores<NexusDbContext>()
.AddDefaultTokenProviders();
```

#### **Cookie Configuration:**
- Login Path: `/Auth/Login`
- Logout Path: `/Auth/Logout`
- Access Denied: `/Auth/AccessDenied`
- Expire: 24 giờ (sliding expiration)

---

### 🔒 **5. Authorization - Role-based:**

Tất cả Controllers đã được bảo vệ với `[Authorize(Roles = "...")]`:

| Area | Role Required | Controllers |
|------|---------------|-------------|
| **Admin** | `Admin` | Dashboard, Account, Vendor, Device, Store, Order (6) |
| **Technician** | `Technician` | Dashboard, Feasibility, Installation, Connection (4) |
| **StoreStaff** | `StoreStaff` | Dashboard, Order, Payment, Customer (4) |
| **Accountant** | `Accountant` | Dashboard, Billing, Invoice, Discount, Report (5) |

---

### 👥 **6. Default Users (Seeded):**

| Email | Password | Role | Mục đích |
|-------|----------|------|----------|
| `admin@nexus.com` | `Admin@123` | Admin | Quản trị viên |
| `technician@nexus.com` | `Tech@123` | Technician | Kỹ thuật viên |
| `staff@nexus.com` | `Staff@123` | StoreStaff | Nhân viên |
| `accountant@nexus.com` | `Account@123` | Accountant | Kế toán |

---

### 🔐 **7. Authentication Flow:**

#### **Login Process:**
1. User nhập email + password
2. Check user tồn tại và IsActive = true
3. Xác thực password
4. Update LastLoginDate
5. Redirect theo role:
   - Admin → `/Admin/Dashboard/Index`
   - Technician → `/Technician/Dashboard/Index`
   - StoreStaff → `/StoreStaff/Dashboard/Index`
   - Accountant → `/Accountant/Dashboard/Index`

#### **Register Process:**
1. User nhập thông tin (FullName, Email, Password)
2. Tạo ApplicationUser mới
3. Assign role mặc định: `StoreStaff`
4. Auto login sau khi đăng ký
5. Redirect → `/StoreStaff/Dashboard/Index`

#### **Logout:**
- POST `/Auth/Logout`
- Clear authentication cookie
- Redirect về `/Auth/Login`

---

### 📊 **8. Authorization Behavior:**

#### **Khi chưa đăng nhập:**
- Truy cập bất kỳ Area nào → Redirect `/Auth/Login`

#### **Khi đã đăng nhập nhưng sai role:**
- Admin cố truy cập `/Technician/...` → `/Auth/AccessDenied`
- Technician cố truy cập `/Admin/...` → `/Auth/AccessDenied`

#### **Khi đã đăng nhập đúng role:**
- Full access vào Area tương ứng ✅

---

### 🛠️ **9. Next Steps - Để sử dụng:**

#### **Bước 1: Tạo Migration**
```bash
dotnet ef migrations add AddIdentity --project Nexus.Data --startup-project Nexus.SystemManage
```

#### **Bước 2: Update Database**
```bash
dotnet ef database update --project Nexus.Data --startup-project Nexus.SystemManage
```

#### **Bước 3: Run Application**
```bash
dotnet run --project Nexus.SystemManage
```

#### **Bước 4: Test Login**
1. Mở browser: `https://localhost:5001/Auth/Login`
2. Đăng nhập với một trong 4 user mặc định
3. Sẽ tự động redirect về Dashboard của role tương ứng

---

### 🎯 **10. URLs:**

#### **Authentication:**
- Login: `https://localhost:5001/Auth/Login`
- Register: `https://localhost:5001/Auth/Register`
- Logout: POST to `https://localhost:5001/Auth/Logout`

#### **Dashboards (Requires Authentication):**
- Admin: `https://localhost:5001/Admin/Dashboard/Index`
- Technician: `https://localhost:5001/Technician/Dashboard/Index`
- StoreStaff: `https://localhost:5001/StoreStaff/Dashboard/Index`
- Accountant: `https://localhost:5001/Accountant/Dashboard/Index`

---

### ⚠️ **11. Important Notes:**

1. **Password Requirements:**
   - Tối thiểu 6 ký tự
   - Phải có chữ HOA
   - Phải có chữ thường
   - Phải có số
   - VD hợp lệ: `Admin@123`, `Tech@123`

2. **Account Lockout:**
   - Sau 5 lần đăng nhập sai → tài khoản bị khóa 5 phút
   - Sau 5 phút tự động unlock

3. **IsActive Field:**
   - Nếu `IsActive = false` → không thể login
   - Admin có thể deactivate user

4. **Email Must Be Unique:**
   - Không thể tạo 2 user cùng email

---

### 🔧 **12. Troubleshooting:**

#### **Nếu lỗi "Database does not exist":**
```bash
dotnet ef database update --project Nexus.Data --startup-project Nexus.SystemManage
```

#### **Nếu lỗi "Role does not exist":**
- Roles tự động tạo khi app start (DbInitializer)
- Kiểm tra bảng `AspNetRoles` trong database

#### **Nếu không redirect sau login:**
- Check role của user trong bảng `AspNetUserRoles`
- Check authorization attribute trên Controller

---

### 📝 **13. Database Tables Created:**

Identity Framework tạo các bảng sau:
- `AspNetUsers` - User accounts
- `AspNetRoles` - Roles (Admin, Technician, StoreStaff, Accountant)
- `AspNetUserRoles` - User-Role mapping
- `AspNetUserClaims` - User claims
- `AspNetRoleClaims` - Role claims
- `AspNetUserLogins` - External logins
- `AspNetUserTokens` - Refresh tokens

---

### ✅ **14. Security Features:**

- ✅ Password hashing (PBKDF2)
- ✅ Account lockout after failed attempts
- ✅ Role-based authorization
- ✅ Anti-forgery tokens
- ✅ Secure cookie authentication
- ✅ Sliding session expiration
- ✅ User active status check

---

## 🎉 **Setup Complete!**

Authentication & Authorization đã sẵn sàng sử dụng!

**Build Status:** ✅ Success (0 Warnings, 0 Errors)

**Next:** Create Migration → Update Database → Run & Test!

