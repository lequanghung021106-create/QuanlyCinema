using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);

// 1. Nạp file cấu hình Ocelot
builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);

// 2. Đăng ký dịch vụ Ocelot
builder.Services.AddOcelot(builder.Configuration);

// 3. Cấu hình CORS (để sau này nếu có gọi từ web thì không bị chặn)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader());
});

var app = builder.Build();

app.UseCors("AllowAll");

// 4. Kích hoạt Ocelot xử lý mọi request đi qua Gateway
await app.UseOcelot();

app.Run();