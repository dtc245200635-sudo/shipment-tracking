# BÁO CÁO TIẾN ĐỘ TUẦN 04: TÍCH HỢP RABBITMQ MESSAGE BROKER & EVENT PUBLISHER

- **Học phần:** Phát triển Hệ thống Phân tán & Ứng dụng Hướng Dịch vụ
- **Đề tài 08:** Hệ thống theo dõi bưu gửi (Postal Tracking System)
- **Thời gian thực hiện:** Tuần 4

---

## 1. Mục tiêu tuần 4
- Nghiên cứu giao thức AMQP (Advanced Message Queuing Protocol) và mô hình trao đổi thông điệp của RabbitMQ: Exchange, Queue, Routing Key, Binding.
- Thiết kế mô hình Publish-Subscribe cho sự kiện thay đổi trạng thái bưu gửi:
  - **Exchange Name:** `postal.events` (Direct Exchange, Durable).
  - **Routing Key:** `shipment.status.changed`.
  - **Queue Name:** `postal.shipment.status.changed`.
- Cấu hình môi trường chạy RabbitMQ bằng **Docker Compose** với Web Management Dashboard.
- Xây dựng lớp phát sự kiện `RabbitMQMessagePublisher` bằng thư viện chính thức `RabbitMQ.Client 7.x` hỗ trợ Async/Await hoàn toàn.
- Thiết kế cơ chế dự phòng và khả năng phục hồi lỗi (Fault Tolerance & In-Memory Fallback): Đảm bảo khi RabbitMQ chưa khởi động, Tracking API vẫn hoạt động trơn tru mà không làm gián đoạn các thao tác của Operator.

---

## 2. Kiến trúc Message Broker với RabbitMQ

```text
[Tracking API: TrackingService]
             |
             | 1. Serialize Event (JSON)
             v
   [RabbitMQMessagePublisher]
             |
             | 2. BasicPublishAsync (Exchange: postal.events, RoutingKey: shipment.status.changed)
             v
+-----------------------------------------------------------+
|                     RABBITMQ BROKER                       |
|                                                           |
|   +--------------------------+                            |
|   | Direct Exchange:         |                            |
|   | "postal.events"          |                            |
|   +--------------------------+                            |
|                |                                          |
|                | Binding: shipment.status.changed         |
|                v                                          |
|   +------------------------------------+                  |
|   | Durable Queue:                     |                  |
|   | "postal.shipment.status.changed"   |                  |
|   +------------------------------------+                  |
+-----------------------------------------------------------+
                                 |
                                 | 3. AMQP Consume (Ack)
                                 v
                    [Notification Service Consumer]
```

---

## 3. Cấu hình Docker Compose cho RabbitMQ

File: `docker-compose.yml`

```yaml
version: '3.8'

services:
  rabbitmq:
    image: rabbitmq:3-management-alpine
    container_name: postal-rabbitmq
    ports:
      - "5672:5672"     # Cổng AMQP protocol
      - "15672:15672"   # Giao diện Web Quản trị RabbitMQ
    environment:
      RABBITMQ_DEFAULT_USER: guest
      RABBITMQ_DEFAULT_PASS: guest
    volumes:
      - rabbitmq_data:/var/lib/rabbitmq

volumes:
  rabbitmq_data:
```

Lệnh khởi chạy: `docker compose up -d`  
Giao diện quản trị: `http://localhost:15672` (Username: `guest`, Password: `guest`).

---

## 4. Xây dựng Event Publisher (`RabbitMQMessagePublisher.cs`)

File: `src/PostalTracking.Infrastructure/Messaging/RabbitMQMessagePublisher.cs`

### 4.1. Cấu hình `RabbitMQSettings.cs`
File: `src/PostalTracking.Infrastructure/Messaging/RabbitMQSettings.cs`
```csharp
public class RabbitMQSettings
{
    public const string SectionName = "RabbitMQ";
    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
    public string ExchangeName { get; set; } = "postal.events";
    public string QueueName { get; set; } = "postal.shipment.status.changed";
    public string RoutingKey { get; set; } = "shipment.status.changed";
    public bool Enabled { get; set; } = true;
}
```

### 4.2. Cài đặt phát tin nhắn bất đồng bộ
Sử dụng `RabbitMQ.Client 7.x` với `CreateConnectionAsync` và `BasicPublishAsync`:

```csharp
public async Task PublishAsync<T>(string queueOrTopic, T message, CancellationToken cancellationToken = default) where T : class
{
    if (!_settings.Enabled) return;

    try
    {
        await EnsureConnectedAsync(cancellationToken);

        var routingKey = string.IsNullOrWhiteSpace(queueOrTopic) ? _settings.RoutingKey : queueOrTopic;
        var json = JsonSerializer.Serialize(message);
        var body = Encoding.UTF8.GetBytes(json);

        var basicProperties = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent, // Tin nhắn được lưu đĩa an toàn
            Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds())
        };

        await _channel!.BasicPublishAsync(
            exchange: _settings.ExchangeName,
            routingKey: routingKey,
            mandatory: false,
            basicProperties: basicProperties,
            body: body,
            cancellationToken: cancellationToken);

        _logger.LogInformation("Published event {Type} to exchange '{Exchange}' with routing key '{RoutingKey}'",
            typeof(T).Name, _settings.ExchangeName, routingKey);
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Failed to publish message {Type} to RabbitMQ. Exception: {Message}", typeof(T).Name, ex.Message);
        // Non-blocking: Không làm sập tiến trình ghi bưu gửi nếu Broker gián đoạn
    }
}
```

---

## 5. Cơ chế In-Memory Channel Fallback

Để đảm bảo tính linh hoạt khi chạy môi trường phát triển cục bộ hoặc khi chưa bật Docker:
- Xây dựng `InMemoryEventChannel` sử dụng `System.Threading.Channels.Channel<ShipmentStatusChangedEvent>`.
- Sự kiện vừa được phát lên RabbitMQ, vừa được đưa vào kênh bộ nhớ nội bộ.
- Nhờ đó, ứng dụng hoạt động 100% trong mọi kịch bản.

---

## 6. Kết quả đạt được trong Tuần 4
- [x] Triển khai thành công cụm RabbitMQ trên Docker với Exchange `postal.events` và Queue `postal.shipment.status.changed`.
- [x] Lập trình hoàn chỉnh `RabbitMQMessagePublisher` đảm bảo chuẩn Persistent Message.
- [x] Tích hợp cơ chế In-memory Event Channel chống lỗi.
- [x] Thử nghiệm phát sự kiện `ShipmentStatusChangedEvent` thành công.

---

## 7. Kế hoạch Tuần 5
- Xây dựng toàn bộ hệ thống Tracking RESTful API cho Operator Client trên dự án `PostalTracking.Api`.
- Hiện thực các endpoint: `POST /shipments`, `GET /shipments/{trackingCode}`, `POST /shipments/{trackingCode}/events`, `GET /shipments/{trackingCode}/history`.
- Tích hợp Swagger / OpenAPI documentation và kiểm thử trực quan.
