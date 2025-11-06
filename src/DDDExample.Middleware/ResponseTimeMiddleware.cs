using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;

namespace DDDExample.Middleware
{
    public class ResponseTimeMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ResponseTimeMiddleware> _logger;
        private readonly long _thresholdMs;
        private readonly bool _logSlowRequests;

        public ResponseTimeMiddleware(
            RequestDelegate next, 
            ILogger<ResponseTimeMiddleware> logger,
            long thresholdMs = 500,
            bool logSlowRequests = true)
        {
            _next = next;
            _logger = logger;
            _thresholdMs = thresholdMs;
            _logSlowRequests = logSlowRequests;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (context.Request.Path.StartsWithSegments("/health") || 
                context.Request.Path.StartsWithSegments("/swagger") ||
                context.Request.Path.StartsWithSegments("/_framework") ||
                context.Request.Path.StartsWithSegments("/favicon.ico"))
            {
                await _next(context);
                return;
            }

            var watch = Stopwatch.StartNew();
            
            try
            {
                context.Response.OnStarting(state =>
                {
                    var httpContext = (HttpContext)state;
                    httpContext.Response.Headers["X-Response-Time"] = $"{watch.ElapsedMilliseconds}ms";
                    return Task.CompletedTask;
                }, context);

                await _next(context);
                
                watch.Stop();
                var responseTime = watch.ElapsedMilliseconds;
                
                if (_logSlowRequests && responseTime > _thresholdMs)
                {
                    _logger.LogWarning("Request {Method} {Path} took {ResponseTime}ms (Threshold: {Threshold}ms)",
                        context.Request.Method,
                        context.Request.Path,
                        responseTime,
                        _thresholdMs);
                }
                else
                {
                    _logger.LogDebug("Request {Method} {Path} took {ResponseTime}ms",
                        context.Request.Method,
                        context.Request.Path,
                        responseTime);
                }
            }
            catch (Exception ex)
            {
                watch.Stop();
                _logger.LogError(ex, "Error processing request {Method} {Path} after {Elapsed}ms",
                    context.Request.Method,
                    context.Request.Path,
                    watch.ElapsedMilliseconds);
                
                if (!context.Response.HasStarted)
                {
                    throw;
                }
                
                _logger.LogWarning("Could not handle error properly because response has already started.");
            }
        }
    }
}
