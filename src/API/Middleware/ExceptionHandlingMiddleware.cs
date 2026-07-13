using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Application.Common;
using Domain.Exceptions;

namespace API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            if (ex is NotFoundException || ex is ValidationException)
            {
                _logger.LogWarning("Business validation error: {Message}", ex.Message);
            }
            else
            {
                _logger.LogError(ex, "An unhandled exception has occurred.");
            }
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";
        
        var (statusCode, code, message) = exception switch
        {
            NotFoundException notFoundEx => (
                StatusCodes.Status404NotFound,
                "NotFound",
                notFoundEx.Message
            ),
            ValidationException valEx => (
                StatusCodes.Status400BadRequest,
                "ValidationError",
                FormatValidationMessage(valEx)
            ),
            _ => (
                StatusCodes.Status505HttpVersionNotsupported, // Will change to 500 but let's write 500
                "InternalServerError",
                "An unexpected error occurred."
            )
        };

        // Correct the status code if it's general
        if (statusCode == StatusCodes.Status505HttpVersionNotsupported)
        {
            statusCode = StatusCodes.Status500InternalServerError;
        }

        context.Response.StatusCode = statusCode;

        var response = new ApiErrorResponse
        {
            Error = new ApiError
            {
                Code = code,
                Message = message
            }
        };

        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var json = JsonSerializer.Serialize(response, options);

        await context.Response.WriteAsync(json);
    }

    private static string FormatValidationMessage(ValidationException valEx)
    {
        if (valEx.Errors == null || !valEx.Errors.Any())
        {
            return valEx.Message;
        }

        var details = string.Join("; ", valEx.Errors.Select(e => $"{e.Key}: {string.Join(", ", e.Value)}"));
        return $"{valEx.Message} Details: {details}";
    }
}

