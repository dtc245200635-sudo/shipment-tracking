var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => "Postal Tracking Notification Service - Khởi tạo Tuần 1");

app.Run();
