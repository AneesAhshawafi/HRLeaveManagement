using HR.LeaveManagement.Api.Middleware;
using HRLeaveManagement.Application;
using HRLeaveManagement.Identity;
using HRLeaveManagement.Infrastructure;
using HRLeaveManagement.Presistence;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddApplicationServices();
var configuration = builder.Configuration;
builder.Services.AddPersistenceServices(configuration);
builder.Services.AddInfrastructureServices(configuration);
builder.Services.AddIdentityServices(configuration);


builder.Services.AddControllers();
//Allowing cross origin requests from any origin, any header and any method.
//This is useful for development and testing purposes,
//but should be restricted in production environments for security reasons.
builder.Services.AddCors(
    options =>
    {
        options.AddPolicy("all", builder =>
        builder.AllowAnyOrigin()
        .AllowAnyHeader()
        .AllowAnyMethod());
    }
    );

builder.Services.AddHttpContextAccessor();
// Register Serilog
//builder.Host.UseSerilog((context, loggerConfig) => loggerConfig
//    .WriteTo.Console()
//    .WriteTo.File(
//        path: "Logs/hr_log-.txt",
//        rollingInterval: RollingInterval.Day));
builder.Host.UseSerilog((context, loggerConfig) => loggerConfig
    .WriteTo.Console()
    .ReadFrom.Configuration(context.Configuration));

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

//applying exceptionMiddleware
app.UseMiddleware<ExceptionMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
//this allows serilog to automatically write to log all activity that's happening in the API
app.UseSerilogRequestLogging();

app.UseHttpsRedirection();

app.UseCors("all");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
