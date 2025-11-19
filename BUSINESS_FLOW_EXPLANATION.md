# GIẢI THÍCH LUỒNG NGHIỆP VỤ - THIẾT BỊ VÀ DỊCH VỤ

## 📋 PHÂN BIỆT: DỊCH VỤ (SERVICE/PLANS) vs THIẾT BỊ (EQUIPMENT)

---

## 1. DỊCH VỤ (SERVICE/PLANS) - Đã hiểu rõ ✅

### Luồng hoạt động:
```
Admin tạo gói dịch vụ (Plans)
    ↓
Ví dụ: "Dial-Up 30 giờ - 130 USD"
    ↓
Khách hàng đăng ký:
  - Online (Nexus.Web)
  - Hoặc tại cửa hàng (Nhân viên cửa hàng đặt)
    ↓
Tạo Order với PlansId
    ↓
Kỹ thuật lắp đặt → Kích hoạt dịch vụ
    ↓
Kế toán tạo hóa đơn tính phí theo Plans.Price
```

**Đặc điểm:**
- Plans là **dịch vụ vô hình** (internet, điện thoại)
- Khách hàng đăng ký để **sử dụng dịch vụ**
- Tính phí theo tháng/quý/năm
- Không có tồn kho, không cần quản lý vật lý

---

## 2. THIẾT BỊ (EQUIPMENT) - Cần làm rõ ❓

### Vấn đề hiện tại:
Trong hệ thống có 2 model:
- **Equipment**: Quản lý từng thiết bị cụ thể (có SerialNumber)
- **Device**: Quản lý loại thiết bị (có StockQuantity)

**Cần xác định rõ: Thiết bị quản lý như thế nào?**

---

## 🎯 ĐỀ XUẤT: LUỒNG QUẢN LÝ THIẾT BỊ

### Kịch bản thực tế trong ngành viễn thông:

#### **Kịch bản 1: Thiết bị là hàng hóa bán kèm**
```
Khách hàng đăng ký dịch vụ Internet
    ↓
Cần thiết bị: Modem/Router để sử dụng
    ↓
Có 2 lựa chọn:
  1. Mua thiết bị (mua đứt)
  2. Thuê thiết bị (trả phí hàng tháng)
    ↓
Nếu mua: Thiết bị được giao cho khách hàng
Nếu thuê: Thiết bị vẫn thuộc công ty, khách hàng trả lại khi hủy dịch vụ
```

#### **Kịch bản 2: Thiết bị là vật tư lắp đặt**
```
Kỹ thuật viên đi lắp đặt
    ↓
Cần mang theo: Cable, Connector, Phone set
    ↓
Lấy từ kho cửa hàng
    ↓
Sử dụng cho khách hàng (có thể tính phí hoặc miễn phí)
```

---

## 📦 ĐỀ XUẤT: CẤU TRÚC QUẢN LÝ THIẾT BỊ

### **Option 1: Quản lý theo từng thiết bị cụ thể (Equipment - hiện tại)**

**Ưu điểm:**
- Track được từng thiết bị bằng SerialNumber
- Biết thiết bị đang ở đâu (StoreId)
- Quản lý bảo hành theo từng thiết bị

**Luồng:**
```
1. Admin nhập thiết bị từ Vendor
   - Tạo Equipment với SerialNumber
   - StoreId = null (chưa phân phối)

2. Admin phân phối thiết bị cho cửa hàng
   - Cập nhật Equipment.StoreId = StoreId
   - Thiết bị chuyển vào kho cửa hàng

3. Khi khách hàng đặt hàng cần thiết bị
   - Nhân viên cửa hàng chọn thiết bị từ kho (Equipment có StoreId = cửa hàng)
   - Tạo OrderDetail link với Equipment
   - Cập nhật Equipment.StoreId = null (đã bán) hoặc giữ nguyên (cho thuê)

4. Kỹ thuật viên lắp đặt
   - Lấy thiết bị từ cửa hàng
   - Lắp đặt cho khách hàng
   - Ghi nhận SerialNumber vào Order/Connection
```

**Phù hợp khi:**
- Thiết bị có giá trị cao (Modem, Router)
- Cần quản lý bảo hành
- Cần track thiết bị cho thuê

---

### **Option 2: Quản lý theo loại thiết bị (Device - có StockQuantity)**

**Ưu điểm:**
- Quản lý tồn kho đơn giản
- Không cần track từng thiết bị

**Luồng:**
```
1. Admin nhập hàng từ Vendor
   - Tạo/Update Device với StockQuantity
   - Device.StoreId = StoreId (phân phối cho cửa hàng)

2. Khi khách hàng đặt hàng
   - Chọn loại thiết bị (Device)
   - Giảm StockQuantity
   - Tạo OrderDetail với DeviceId

3. Kỹ thuật viên lấy thiết bị từ kho
   - Không cần track SerialNumber cụ thể
```

**Phù hợp khi:**
- Thiết bị giá trị thấp (Cable, Connector)
- Không cần quản lý bảo hành theo SerialNumber
- Quản lý tồn kho đơn giản

---

## 🎯 ĐỀ XUẤT: KẾT HỢP CẢ HAI

### **Cấu trúc đề xuất:**

#### **1. Equipment (Thiết bị có giá trị cao - cần track)**
- **Modem, Router, Phone set**
- Quản lý theo SerialNumber
- Có StoreId (đang ở cửa hàng nào)
- Có thể link với Order/Connection (thiết bị nào đang dùng)

**Luồng:**
```
Admin → Nhập từ Vendor → Phân phối cho Store → Bán/Cho thuê cho khách hàng
```

#### **2. Device (Vật tư lắp đặt - quản lý tồn kho)**
- **Cable, Connector, Adapter**
- Quản lý theo StockQuantity
- Có StoreId (tồn kho ở cửa hàng nào)
- Link với OrderDetail (số lượng sử dụng)

**Luồng:**
```
Admin → Nhập từ Vendor → Phân phối cho Store → Kỹ thuật lấy dùng
```

---

## 📝 LUỒNG CHI TIẾT: QUẢN LÝ THIẾT BỊ

### **Bước 1: Admin nhập hàng từ Vendor**

**Tình huống:**
- Vendor giao 50 modem, mỗi modem có SerialNumber riêng

**Hành động:**
```
Admin → DeviceController → DeviceCreate
- Nhập từng Equipment với SerialNumber
- Hoặc import hàng loạt từ file Excel
- StoreId = null (chưa phân phối)
- VendorId = Vendor đã nhập hàng
```

**View cần có:**
- Form nhập thiết bị
- Import Excel (nếu cần)
- Danh sách thiết bị chưa phân phối

---

### **Bước 2: Admin phân phối thiết bị cho cửa hàng**

**Tình huống:**
- Cửa hàng A cần 20 modem
- Cửa hàng B cần 15 modem

**Hành động:**
```
Admin → DeviceController → DeviceDistribute
- Chọn thiết bị (Equipment)
- Chọn cửa hàng đích (Store)
- Cập nhật Equipment.StoreId = StoreId
- Có thể tạo bản ghi "Transfer" để track lịch sử
```

**View cần có:**
- Form phân phối thiết bị
- Danh sách thiết bị theo cửa hàng
- Báo cáo tồn kho theo cửa hàng

---

### **Bước 3: Nhân viên cửa hàng đặt đơn hàng**

**Tình huống:**
- Khách hàng đăng ký Internet + cần mua Modem

**Hành động:**
```
StoreStaff → OrderController → OrderCreate
- Chọn Plans (gói dịch vụ)
- Chọn Equipment từ kho cửa hàng (Equipment có StoreId = cửa hàng)
- Tính TotalAmount = Plans.Price + Equipment.Price
- Tạo OrderDetail link với Equipment
```

**View cần có:**
- Form đặt hàng
- Dropdown chọn Equipment (chỉ hiển thị thiết bị có StoreId = cửa hàng)
- Hiển thị tồn kho thiết bị

---

### **Bước 4: Kỹ thuật viên lắp đặt**

**Tình huống:**
- Kỹ thuật viên nhận đơn hàng đã duyệt
- Cần lấy thiết bị từ cửa hàng để lắp đặt

**Hành động:**
```
Technician → InstallationController → Complete
- Xác nhận đã lấy thiết bị từ cửa hàng
- Lắp đặt cho khách hàng
- Ghi nhận SerialNumber vào Connection
- Cập nhật Equipment (có thể giữ StoreId hoặc set null nếu đã bán)
```

**View cần có:**
- Danh sách đơn hàng cần lắp đặt
- Form hoàn thành lắp đặt
- Ghi nhận SerialNumber thiết bị đã lắp

---

## 🔧 CẦN BỔ SUNG VÀO HỆ THỐNG

### **1. Model Equipment cần thêm:**
```csharp
public class Equipment
{
    // ... các field hiện có ...
    
    // Thêm:
    public EquipmentStatus Status { get; set; } = EquipmentStatus.InStock;
    // InStock = Đang trong kho
    // Assigned = Đã gán cho đơn hàng
    // Installed = Đã lắp đặt
    // Sold = Đã bán
    // Returned = Đã trả lại
    
    public int? OrderId { get; set; } // Link với Order nếu đã bán/cho thuê
    public int? ConnectionId { get; set; } // Link với Connection nếu đang sử dụng
}
```

### **2. Controller cần thêm:**
- `DeviceController.Distribute()` - Phân phối thiết bị
- `DeviceController.Transfer()` - Chuyển thiết bị giữa các cửa hàng
- `DeviceController.Inventory()` - Báo cáo tồn kho

### **3. View cần thêm:**
- Form phân phối thiết bị
- Báo cáo tồn kho theo cửa hàng
- Lịch sử chuyển thiết bị

---

## ❓ CÂU HỎI CẦN XÁC NHẬN

1. **Thiết bị có bán cho khách hàng không?**
   - Nếu có → Cần track SerialNumber (Equipment)
   - Nếu không → Chỉ cho thuê → Vẫn cần track

2. **Thiết bị có giá trị như thế nào?**
   - Cao (Modem, Router) → Cần quản lý chi tiết (Equipment)
   - Thấp (Cable) → Quản lý tồn kho (Device)

3. **Có cần quản lý bảo hành không?**
   - Có → Cần SerialNumber (Equipment)
   - Không → Có thể dùng Device

4. **Thiết bị có thể chuyển giữa các cửa hàng không?**
   - Có → Cần chức năng Transfer
   - Không → Chỉ phân phối một lần

---

## 💡 KẾT LUẬN

**Đề xuất:**
- **Equipment**: Quản lý thiết bị có giá trị cao (Modem, Router, Phone)
  - Track theo SerialNumber
  - Phân phối cho cửa hàng
  - Link với Order/Connection
  
- **Device**: Quản lý vật tư lắp đặt (Cable, Connector)
  - Quản lý tồn kho (StockQuantity)
  - Phân phối cho cửa hàng
  - Link với OrderDetail

**Luồng chính:**
```
Admin nhập từ Vendor → Phân phối cho Store → 
Nhân viên cửa hàng bán/cho thuê → 
Kỹ thuật lắp đặt → 
Ghi nhận SerialNumber vào Connection
```

