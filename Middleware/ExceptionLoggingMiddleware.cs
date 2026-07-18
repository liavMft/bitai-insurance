using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace BitAi.Insurance.Web.Middleware
{
    /// <summary>
    /// Middleware that catches all unhandled exceptions in the HTTP request pipeline,
    /// logs them with the request context and Correlation ID, and then rethrows them.
    /// </summary>
    public class ExceptionLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionLoggingMiddleware> _logger;

        public ExceptionLoggingMiddleware(RequestDelegate next, ILogger<ExceptionLoggingMiddleware> logger)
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
                var correlationId = context.Items["CorrelationId"]?.ToString();
                var path = context.Request.Path;
                var method = context.Request.Method;
                
                _logger.LogError(ex, "[{CorrelationId}] Unhandled exception caught during {Method} {Path}: {Message}", 
                    correlationId, method, path, ex.Message);
                
                throw; // Rethrow to allow standard exception handling middleware / pages to run
            }
        }
    }
}
