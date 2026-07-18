namespace BitAi.Insurance.Web.Middleware
{
    /// <summary>
    /// Middleware that assigns a unique Correlation ID to every request
    /// for distributed tracing and structured logging.
    /// </summary>
    public class CorrelationIdMiddleware
    {
        private readonly RequestDelegate _next;

        public CorrelationIdMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var correlationId = Guid.NewGuid().ToString("N")[..8];
            context.Items["CorrelationId"] = correlationId;
            context.Response.Headers["X-Correlation-ID"] = correlationId;

            await _next(context);
        }
    }
}
