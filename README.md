# Đề tài 08: Hệ thống Theo dõi Bưu gửi (Postal Tracking System)

Hệ thống quản lý và theo dõi hành trình của bưu gửi qua nhiều điểm xử lý, phát sự kiện khi trạng thái bưu gửi thay đổi và thông báo đến người dùng đang theo dõi.

---

## 1. Tiến độ thực hiện (Cập nhật đến Tuần 3)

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

### Tuần 3: Thiết kế Cơ sở dữ liệu SQLite & Entity Framework Core
- Lựa chọn giải pháp lưu trữ dữ liệu bền vững: SQLite kết hợp Entity Framework Core.
- Xây dựng `TrackingDbContext` sử dụng Fluent API cấu hình quan hệ bảng, Unique Index trên `TrackingCode` và xóa liên đới (Cascade Delete).
- Hiện thực tầng dịch vụ `TrackingService`: Tạo bưu gửi kèm sự kiện gốc, cập nhật vị trí & trạng thái tại các điểm xử lý, tra cứu trạng thái và toàn bộ lịch sử hành trình.
- Viết các ca kiểm thử Unit Tests tự động trên In-Memory SQLite trong `TrackingServiceTests`.
- Báo cáo chi tiết: [BaoCao_8Tuan/Tuan_03_Co_So_Du_Lieu_SQLite_Va_EF_Core.md](BaoCao_8Tuan/Tuan_03_Co_So_Du_Lieu_SQLite_Va_EF_Core.md)

---

## 2. Kiểm thử tự động (Unit Tests)

```bash
dotnet test
```

Tất cả các ca kiểm thử sinh mã bưu gửi và nghiệp vụ cơ sở dữ liệu đều đạt **100% Passed (5/5 Tests)**:
- `TrackingCodeGeneratorTests.GenerateCode_ShouldStartWithVNAndBeValidFormat`: PASSED
- `TrackingCodeGeneratorTests.GenerateCode_ShouldGenerateUniqueCodes`: PASSED
- `TrackingServiceTests.CreateShipment_ShouldCreateShipmentAndInitialEvent`: PASSED
- `TrackingServiceTests.AddEvent_ShouldUpdateStatusAndAppendHistory`: PASSED
- `TrackingServiceTests.AddEvent_WithNonExistentCode_ShouldReturnNull`: PASSED
