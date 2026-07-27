using FastEndpoints;
using FastEndpoints.Swagger;
using Microsoft.EntityFrameworkCore;
using Serilog;
using ShippingAPI.Data;

var builder = WebApplication.CreateBuilder(args);

// Ensure environment variables (e.g., DB_PASSWORD) are available to configuration
builder.Configuration.AddEnvironmentVariables();

// Configure Serilog
builder.Host.UseSerilog((context, config) =>
    config.ReadFrom.Configuration(context.Configuration));

// Add services
builder.Services.AddFastEndpoints();
builder.Services.SwaggerDocument();

builder.Services.AddDbContext<ShippingDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddHealthChecks()
    .AddDbContextCheck<ShippingDbContext>();

var app = builder.Build();

// Middleware pipeline
app.UseFastEndpoints();
app.UseSwaggerGen();
app.MapHealthChecks("/healthz");

app.Run();
