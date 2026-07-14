# Quy tắc nghiệp vụ

## Phương tiện

- Một xe chỉ được thực hiện một chuyến tại một thời điểm.
- Xe đang bảo trì không được phân công.
- Xe hết hạn đăng kiểm không được tạo chuyến.

---

## Tài xế

- Một tài xế chỉ được nhận một chuyến tại một thời điểm.
- GPLX hết hạn không được phân công.
- Tài xế nghỉ việc không được nhận chuyến.

---

## Đơn vận chuyển

Một đơn hàng có các trạng thái:

- Chờ xác nhận
- Đã xác nhận
- Chờ lấy hàng
- Đang lấy hàng
- Đang vận chuyển
- Đã giao
- Đã hủy

Không được chuyển trạng thái ngược.

---

## Thanh toán

Có các trạng thái:

- Chưa thanh toán
- Thanh toán một phần
- Đã thanh toán

Không được thanh toán lớn hơn tổng tiền.

---

## Kho

Không được xuất kho khi số lượng không đủ.

---

## Hàng hóa

Không được xóa hàng hóa đang nằm trong đơn vận chuyển.

---

## Chuyến đi

Một chuyến phải có:

- Xe
- Tài xế
- Đơn hàng

Thiếu một trong ba thì không được tạo.

---

## Validation

Biển số xe không được trùng.

GPLX không được trùng.

Mã khách hàng không được trùng.

Mã đơn hàng không được trùng.

Email đúng định dạng.

Số điện thoại đúng định dạng.

Trọng lượng hàng không vượt tải trọng xe.

---

## Soft Delete

Không xóa dữ liệu vật lý.

Chỉ cập nhật:

IsDeleted = true

---

## Audit

Lưu lịch sử:

- Thêm
- Sửa
- Xóa
- Đăng nhập
- Đăng xuất

---

## Phân quyền

Admin

Toàn quyền.

Điều phối

Quản lý xe, tài xế, đơn hàng.

Kho

Quản lý kho.

Kế toán

Quản lý thanh toán.

Tài xế

Chỉ xem chuyến của mình.