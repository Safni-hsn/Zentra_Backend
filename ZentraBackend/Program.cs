using Microsoft.EntityFrameworkCore;
using ZentraBackend.Data;
using ZentraBackend.Zentra;
using ZentraBackend.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowLocal58814", policy =>
    {
        policy
            .WithOrigins("*");
    });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite(builder.Configuration.GetConnectionString("Default")));

// Zentra HTTP client
builder.Services.AddHttpClient<ZentraClient>();

// Sync service
builder.Services.AddScoped<ZentraSyncService>();
builder.Services.AddHostedService<ZentraHourlySyncWorker>();

builder.WebHost.UseUrls("http://0.0.0.0:5216");

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();
app.Run();