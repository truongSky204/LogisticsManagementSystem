# Dashboard

## Mục tiêu

Trang Dashboard là trang đầu tiên sau khi người dùng đăng nhập.

Mục tiêu là cung cấp cái nhìn tổng quan về tình trạng hoạt động của doanh nghiệp vận tải.

---

# Chức năng

Hiển thị:

- Tổng số phương tiện
- Phương tiện đang hoạt động
- Phương tiện đang bảo trì
- Tổng số tài xế
- Tổng số khách hàng
- Tổng số đơn vận chuyển
- Đơn đang vận chuyển
- Đơn đã hoàn thành
- Doanh thu tháng
- Chi phí tháng

---

# Biểu đồ

Hiển thị:

- Doanh thu theo tháng
- Đơn hàng theo trạng thái
- Chi phí vận hành
- Hiệu suất phương tiện
- Top tuyến đường

Sử dụng Chart.js.

---

# Danh sách

Hiển thị:

- Đơn vận chuyển mới
- Xe sắp bảo trì
- GPLX sắp hết hạn
- Đơn giao trễ

---

# Dữ liệu

Sử dụng dữ liệu thật từ SQL Server thông qua Entity Framework Core.

- Doanh thu lấy từ các khoản thanh toán đã ghi nhận.
- Chi phí tổng hợp từ chi phí, nhiên liệu và bảo trì.
- Hiệu suất phương tiện và tuyến đường lấy từ chuyến đi.
- Cảnh báo bảo trì và GPLX hiển thị trong 30 ngày tới.

---

# Giao diện

Card thống kê.

Biểu đồ.

Bảng.

Responsive.

---

# Điều hướng

Dashboard là trang mặc định sau khi đăng nhập.

---

# Tiêu chí hoàn thành

- Có DashboardController
- Có Dashboard View
- Có Layout
- Có Sidebar
- Có Header
- Có Chart
- Build thành công
