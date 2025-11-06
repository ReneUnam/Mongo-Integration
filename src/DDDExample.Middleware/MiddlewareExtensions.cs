using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;

namespace DDDExample.Middleware
{
    public static class MiddlewareExtensions
    {
        public static IServiceCollection AddResponseTimeMiddleware(this IServiceCollection services)
        {
            services.Configure<ResponseTimeOptions>(options =>
            {
                options.ThresholdMs = 500;
                options.LogSlowRequests = true;
            });
            
            return services;
        }

        public static IServiceCollection AddResponseTimeMiddleware(this IServiceCollection services, 
            Action<ResponseTimeOptions> configureOptions)
        {
            services.Configure(configureOptions);
            return services.AddResponseTimeMiddleware();
        }

        public static IApplicationBuilder UseResponseTimeMiddleware(this IApplicationBuilder builder)
        {
            var options = builder.ApplicationServices.GetService<IOptions<ResponseTimeOptions>>()?.Value 
                ?? new ResponseTimeOptions();
                
            return builder.UseMiddleware<ResponseTimeMiddleware>(
                builder.ApplicationServices.GetRequiredService<ILogger<ResponseTimeMiddleware>>(),
                options.ThresholdMs,
                options.LogSlowRequests);
        }
    }

    public class ResponseTimeOptions
    {
        public long ThresholdMs { get; set; }
        public bool LogSlowRequests { get; set; }
    }
}
