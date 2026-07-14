# AGENTS.md

# Hệ thống Quản lý Vận tải và Logistics

Tài liệu này quy định cách Codex làm việc trong dự án.

---

# Quy trình làm việc

Trước khi thực hiện bất kỳ chức năng nào, luôn đọc theo thứ tự:

1. docs/overview.md
2. docs/architecture.md
3. docs/technology.md
4. docs/business-rules.md
5. File module tương ứng trong docs/modules/

Không bỏ qua bất kỳ tài liệu nào.

---

# Công nghệ sử dụng

- ASP.NET Core MVC
- .NET 8
- C#
- Razor View
- Bootstrap 5
- SQL Server
- Entity Framework Core
- ASP.NET Core Identity

---

# Kiến trúc dự án

Controller

↓

Service

↓

Repository

↓

Entity Framework Core

↓

SQL Server

---

# Quy tắc lập trình

- Controller không chứa Business Logic.
- Business Logic đặt trong Service.
- Truy cập Database thông qua Repository.
- Razor View chỉ sử dụng ViewModel.
- Không truyền Entity trực tiếp ra View.
- Sử dụng Dependency Injection.
- Ưu tiên async/await.

---

# Quy tắc giao diện

- Toàn bộ giao diện sử dụng tiếng Việt.
- Comment trong code sử dụng tiếng Anh.
- Bootstrap 5.
- Responsive trên Desktop, Tablet và Mobile.
- Sidebar và Header dùng chung.
- Sử dụng Toastr cho thông báo.
- Sử dụng SweetAlert2 cho hộp thoại xác nhận.
- Badge hiển thị trạng thái.
- Card bo góc và có shadow nhẹ.

---

# Quy trình sau khi lập trình

Sau mỗi lần hoàn thành chức năng:

1. Chạy dotnet restore (nếu cần)
2. Chạy dotnet build
3. Sửa toàn bộ lỗi build
4. Báo cáo các file đã thay đổi
5. Không sửa các module không liên quan

---

# Mục tiêu

Xây dựng hệ thống Quản lý Vận tải và Logistics sạch, dễ mở rộng và phù hợp để phát triển thành hệ thống thực tế.