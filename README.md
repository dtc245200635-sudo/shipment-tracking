# Đề tài 08: Hệ thống Theo dõi Bưu gửi (Postal Tracking System)

Hệ thống quản lý và theo dõi hành trình của bưu gửi qua nhiều điểm xử lý, phát sự kiện khi trạng thái bưu gửi thay đổi và thông báo đến người dùng đang theo dõi.

---

## 1. Tiến độ thực hiện (Cập nhật đến Tuần 2)

### Tuần 1: Khảo sát bài toán & Thiết kế kiến trúc hệ thống
- Đặc tả yêu cầu chức năng & phi chức năng của hệ thống theo dõi bưu chính.
- Thiết kế kiến trúc phân tán hướng sự kiện:
  ```text
  Operator Client -> Tracking API -> SQLite Database
                           |
                           | Event
                           v
                        RabbitMQ -> Notification Service -> Customer Client
  ```
- Khởi tạo cấu trúc giải pháp .NET và phân chia 5 dự án thành phần.
- Báo cáo chi tiết: [BaoCao_8Tuan/Tuan_01_Khao_Sat_Va_Kien_Truc_He_Thong.md](BaoCao_8Tuan/Tuan_01_Khao_Sat_Va_Kien_Truc_He_Thong.md)

### Tuần 2: Thiết kế Domain Models, Enums, DTOs & Thuật toán sinh mã
- Định nghĩa Enum trạng thái bưu gửi `ShipmentStatus`: `Created`, `InTransit`, `AtHub`, `Delivered`, `Failed`.
- Thiết kế thực thể nghiệp vụ: `Shipment`, `ShipmentEvent`.
- Thiết kế Event Contract: `ShipmentStatusChangedEvent` cho RabbitMQ.
- Xây dựng hệ thống DTOs trao đổi dữ liệu: `CreateShipmentRequest`, `AddShipmentEventRequest`, `ShipmentResponse`, `ShipmentHistoryResponse`.
- Cài đặt thuật toán sinh mã vận đơn tự động chuẩn bưu chính `TrackingCodeGenerator` (`VN{yyMMdd}{XXXXX}`).
- Viết Unit Tests kiểm thử sinh mã ngẫu nhiên duy nhất trong `TrackingCodeGeneratorTests`.
- Báo cáo chi tiết: [BaoCao_8Tuan/Tuan_02_Thiet_Ke_Domain_Models_Va_Sinh_Ma.md](BaoCao_8Tuan/Tuan_02_Thiet_Ke_Domain_Models_Va_Sinh_Ma.md)

---

## 2. Kiểm thử tự động (Unit Tests)

```bash
dotnet test
```

Tất cả các ca kiểm thử sinh mã ngẫu nhiên và tính duy nhất của mã vận đơn đều đạt **100% Passed**.
