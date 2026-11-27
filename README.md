# Đề tài 08: Hệ thống Theo dõi Bưu gửi (Postal Tracking System)

Hệ thống quản lý và theo dõi hành trình của bưu gửi qua nhiều điểm xử lý, phát sự kiện khi trạng thái bưu gửi thay đổi và thông báo đến người dùng đang theo dõi.

---

## 1. Tiến độ thực hiện: Tuần 1 - Khảo sát bài toán & Thiết kế kiến trúc

Trong Tuần 1, nhóm đã hoàn thành các nội dung:
1. **Khảo sát & Phân tích yêu cầu bài toán:**
   - Đặc tả yêu cầu chức năng: Quản lý bưu gửi, sinh mã tự động, cập nhật hành trình (`Created`, `InTransit`, `AtHub`, `Delivered`, `Failed`), lưu lịch sử, phát sự kiện qua RabbitMQ và gửi thông báo tới khách hàng.
   - Đặc tả yêu cầu phi chức năng: Kiến trúc hướng sự kiện (Event-Driven Architecture), tính bất đồng bộ, tính mở rộng và khả năng phục hồi lỗi.
2. **Thiết kế kiến trúc hệ thống:**
   ```text
   Operator Client -> Tracking API -> SQLite Database
                            |
                            | Event
                            v
                         RabbitMQ -> Notification Service -> Customer Client
   ```
3. **Khởi tạo cấu trúc giải pháp C# .NET:**
   - `src/PostalTracking.Core`: Tầng chứa Domain Models, Enums, DTOs, Event Contracts.
   - `src/PostalTracking.Infrastructure`: Tầng Data Access (EF Core SQLite) & Message Broker.
   - `src/PostalTracking.Api`: Tầng Web API cung cấp RESTful endpoints cho Operator Client.
   - `src/PostalTracking.NotificationService`: Dịch vụ nền tiêu thụ tin nhắn từ RabbitMQ và đẩy thông báo.
   - `tests/PostalTracking.Tests`: Dự án kiểm thử tự động xUnit.
4. **Báo cáo chi tiết tuần 1:** [BaoCao_8Tuan/Tuan_01_Khao_Sat_Va_Kien_Truc_He_Thong.md](BaoCao_8Tuan/Tuan_01_Khao_Sat_Va_Kien_Truc_He_Thong.md)

---

## 2. Hướng dẫn khởi chạy ban đầu

```bash
dotnet restore
dotnet build
```
Toàn bộ 5 dự án thành phần biên dịch thành công 0 lỗi.
