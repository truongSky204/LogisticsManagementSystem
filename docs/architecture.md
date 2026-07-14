# Kiến trúc hệ thống

## Mô hình

Dự án sử dụng kiến trúc ASP.NET Core MVC kết hợp Repository Pattern và Service Layer.

---

## Các tầng

### Presentation Layer

Bao gồm:

- Controller
- Razor View
- ViewModel

Chịu trách nhiệm hiển thị giao diện.

---

### Service Layer

Chịu trách nhiệm:

- Xử lý nghiệp vụ
- Kiểm tra dữ liệu
- Gọi Repository

---

### Repository Layer

Chịu trách nhiệm:

- Truy vấn dữ liệu
- CRUD
- Phân trang
- Tìm kiếm

Không xử lý nghiệp vụ.

---

### Database

SQL Server

Entity Framework Core Code First

---

## Nguyên tắc

- Controller không xử lý nghiệp vụ.
- Service xử lý toàn bộ nghiệp vụ.
- Repository chỉ làm việc với Database.
- View chỉ sử dụng ViewModel.
- Áp dụng Dependency Injection.
- Hỗ trợ Soft Delete.