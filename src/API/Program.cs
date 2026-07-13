using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using Serilog;
using API.Extensions;
using Infrastructure.Extensions;

if (AppDomain.CurrentDomain.FriendlyName.Contains("testhost"))
{
    Log.Logger = new LoggerConfiguration()
        .WriteTo.Console()
        .CreateLogger();
}
else
{
    Log.Logger = new LoggerConfiguration()
        .WriteTo.Console()
        .CreateBootstrapLogger();
}

try
{
    Log.Information("Starting web application");

    var builder = WebApplication.CreateBuilder(args);

    // Use Serilog for structured logging
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services));

    // Add infrastructure and database services (DbContext and repositories)
    builder.Services.AddInfrastructureServices(builder.Configuration);

    // Add application services (AutoMapper, FluentValidation, and Business services)
    builder.Services.AddApplicationServices();

    // Add JWT Authentication services
    builder.Services.AddAuthServices(builder.Configuration);

    // Configure Response Compression
    builder.Services.AddResponseCompression(options =>
    {
        options.EnableForHttps = true;
    });

    // Configure CORS Policy
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("CorsPolicy", policy =>
        {
            policy.AllowAnyOrigin()
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
    });

    // Add controllers support with global Validation Action Filter
    builder.Services.AddControllers(options =>
    {
        options.Filters.Add<API.Filters.ValidationFilter>();
    });

    // Configure Swagger with XML comments
    builder.Services.AddSwaggerServices();

    // Register API Versioning services
    builder.Services.AddVersioningServices();

    var app = builder.Build();

    // Auto-apply database migrations on startup with a retry loop for container orchestration boot delays
    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<Microsoft.Extensions.Logging.ILogger<Program>>();
        var context = services.GetRequiredService<Infrastructure.Data.ApplicationDbContext>();
        
        int retries = 6;
        while (retries > 0)
        {
            try
            {
                logger.LogInformation("Checking database migrations...");
                if (context.Database.IsRelational())
                {
                    context.Database.Migrate();
                    logger.LogInformation("Database migrations verified and applied successfully.");
                }
                else
                {
                    context.Database.EnsureCreated();
                    logger.LogInformation("In-memory database created successfully.");
                }
                break;
            }
            catch (Exception ex)
            {
                retries--;
                logger.LogWarning("SQL Server connection attempt failed. Retrying... {RetriesLeft} attempts left.", retries);
                if (retries == 0)
                {
                    logger.LogError(ex, "Could not apply database migrations. Application might fail to run.");
                    throw;
                }
                System.Threading.Thread.Sleep(5000); // Wait 5 seconds before retrying
            }
        }
    }

    // Enable security headers to protect against common web vulnerabilities
    app.Use(async (context, next) =>
    {
        context.Response.Headers.Append("X-Frame-Options", "DENY");
        context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
        context.Response.Headers.Append("Referrer-Policy", "no-referrer");
        context.Response.Headers.Append("Content-Security-Policy", "default-src 'none'; frame-ancestors 'none'; sandbox;");
        context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
        await next();
    });

    // Enable response compression
    app.UseResponseCompression();

    // Enable Serilog Request Logging (logs every HTTP request automatically)
    app.UseSerilogRequestLogging();

    // Enable global custom exception handling middleware
    app.UseCustomExceptionHandling();

    // Configure HTTP pipeline
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }
    else
    {
        app.UseHttpsRedirection();
    }

    app.UseCors("CorsPolicy");

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    app.Run();
}
catch (Exception ex) when (ex.GetType().Name != "HostAbortedException")
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
