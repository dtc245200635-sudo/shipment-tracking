var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => "Postal Tracking API - Khởi tạo Tuần 1");

app.Run();
