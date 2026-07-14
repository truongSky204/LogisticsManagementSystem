# Thiết kế cơ sở dữ liệu

## Mục tiêu

Hệ thống sử dụng SQL Server và Entity Framework Core theo phương pháp Code First.

Mỗi Entity phải:

- Có khóa chính.
- Có khóa ngoại phù hợp.
- Hỗ trợ Migration.
- Hỗ trợ Seed Data.
- Hỗ trợ Soft Delete nếu cần.

---

# Các bảng chính

## Người dùng

- Users
- Roles

Sử dụng ASP.NET Core Identity.

---

## Phương tiện

Vehicles

Thông tin:

- Mã phương tiện
- Biển số
- Loại xe
- Hãng xe
- Năm sản xuất
- Tải trọng
- Màu xe
- Ngày đăng kiểm
- Ngày hết hạn đăng kiểm
- Trạng thái
- Ghi chú

---

VehicleTypes

Thông tin:

- Tên loại xe
- Mô tả

---

## Tài xế

Drivers

Thông tin:

- Mã tài xế
- Họ tên
- Ngày sinh
- Giới tính
- CCCD
- Địa chỉ
- Điện thoại
- Email
- GPLX
- Hạng GPLX
- Ngày cấp
- Ngày hết hạn
- Trạng thái

---

## Khách hàng

Customers

Thông tin:

- Mã khách hàng
- Tên
- Người liên hệ
- Điện thoại
- Email
- Địa chỉ
- Loại khách hàng
- Trạng thái

---

## Hàng hóa

Goods

Thông tin:

- Mã hàng
- Tên hàng
- Loại hàng
- Đơn vị tính
- Trọng lượng
- Giá trị
- Điều kiện bảo quản

---

GoodsTypes

- Tên loại
- Mô tả

---

## Đơn vận chuyển

TransportOrders

Thông tin:

- Mã đơn
- Khách hàng
- Điểm lấy
- Điểm giao
- Ngày tạo
- Ngày giao dự kiến
- Trạng thái
- Thanh toán

---

TransportOrderItems

Thông tin:

- Đơn hàng
- Hàng hóa
- Số lượng
- Đơn giá

---

## Chuyến đi

Trips

Thông tin:

- Mã chuyến
- Đơn hàng
- Xe
- Tài xế
- Tuyến đường
- Thời gian bắt đầu
- Thời gian kết thúc
- Trạng thái

---

## Tuyến đường

Routes

Thông tin:

- Điểm đi
- Điểm đến
- Khoảng cách
- Chi phí
- Thời gian

---

## Kho

Warehouses

Thông tin:

- Tên kho
- Địa chỉ
- Sức chứa
- Người quản lý

---

WarehouseItems

Thông tin:

- Kho
- Hàng hóa
- Số lượng

---

## Bảo trì

MaintenanceRecords

Thông tin:

- Xe
- Loại bảo trì
- Ngày
- Chi phí
- Trạng thái

---

## Nhiên liệu

FuelTransactions

Thông tin:

- Xe
- Tài xế
- Số lít
- Đơn giá
- Thành tiền

---

## Chi phí

Expenses

Thông tin:

- Loại chi phí
- Chuyến đi
- Xe
- Số tiền
- Ghi chú

---

## Thanh toán

Payments

Thông tin:

- Đơn hàng
- Khách hàng
- Số tiền
- Ngày thanh toán
- Trạng thái

---

## Audit Log

AuditLogs

Lưu lịch sử:

- Thêm
- Sửa
- Xóa
- Đăng nhập
- Đăng xuất

---

# Quan hệ

VehicleType

1 ---- n

Vehicle

Vehicle

1 ---- n

Trip

Driver

1 ---- n

Trip

Customer

1 ---- n

TransportOrder

TransportOrder

1 ---- n

TransportOrderItem

Goods

1 ---- n

TransportOrderItem

Warehouse

1 ---- n

WarehouseItem

Goods

1 ---- n

WarehouseItem

---

# Quy ước Entity

Mỗi Entity nên có:

Id

CreatedAt

UpdatedAt

CreatedBy

UpdatedBy

IsDeleted

Status