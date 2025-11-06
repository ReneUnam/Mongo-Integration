# Guía de Instalación: Métrica de Tiempo de Respuesta de la API

## Requisitos Previos
- .NET 8.0 SDK o superior
- Visual Studio 2022 o VS Code
- Paquetes NuGet:
  - `Microsoft.AspNetCore.Http.Abstractions`
  - `Microsoft.Extensions.Logging.Abstractions`
  - `Microsoft.Extensions.Options`

## Implementación del Middleware

### 1. ResponseTimeMiddleware.cs

```csharp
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
            _next = next ?? throw new ArgumentNullException(nameof(next));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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
```

### 2. MiddlewareExtensions.cs

```csharp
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
        public long ThresholdMs { get; set; } = 500;
        public bool LogSlowRequests { get; set; } = true;
    }
}
```

## Pasos de Instalación

1. **Crear el proyecto de middleware** (si no existe):
   ```bash
   dotnet new classlib -n DDDExample.Middleware
   cd DDDExample.Middleware
   dotnet add package Microsoft.AspNetCore.Http.Abstractions
   dotnet add package Microsoft.Extensions.Logging.Abstractions
   dotnet add package Microsoft.Extensions.Options
   ```

2. **Agregar referencia al proyecto de middleware** desde el proyecto API:
   ```bash
   dotnet add reference ../DDDExample.Middleware/DDDExample.Middleware.csproj
   ```

3. **Configurar el middleware** en `Program.cs`:
   ```csharp
   // Agregar antes de builder.Build()
   builder.Services.AddResponseTimeMiddleware(options =>
   {
       options.ThresholdMs = 500; // Umbral para registrar solicitudes lentas
       options.LogSlowRequests = true;
   });
   
   // ... otros servicios ...
   
   var app = builder.Build();
   
   // Agregar después de UseRouting() y antes de UseAuthorization()
   app.UseResponseTimeMiddleware();
   ```

## Configuración

### Opciones de configuración

El middleware acepta las siguientes opciones:

```csharp
public class ResponseTimeOptions
{
    public long ThresholdMs { get; set; } = 500;
    public bool LogSlowRequests { get; set; } = true;
}
```

### Rutas excluidas por defecto

El middleware excluye automáticamente las siguientes rutas:
- `/health`
- `/swagger`
- `/_framework`
- `/favicon.ico`

## Verificación

1. Inicia la aplicación:
   ```bash
   dotnet run --project src/DDDExample.API
   ```

2. Realiza peticiones a los endpoints de la API

3. Verifica los logs para ver los tiempos de respuesta:
   ```
   warn: DDDExample.Middleware.ResponseTimeMiddleware[0]
         Request GET /api/products took 650ms (Threshold: 500ms)
   ```

4. Verifica el encabezado de respuesta `X-Response-Time`

## Solución de Problemas

- **No se registran tiempos**:
  - Verifica que el middleware esté registrado después de `UseRouting()`
  - Asegúrate de que la ruta no esté en la lista de rutas excluidas

- **Tiempos incorrectos**:
  - Verifica que no haya otros middlewares que puedan afectar el flujo
  - Revisa si hay operaciones asíncronas que no estén siendo esperadas correctamente

- **Errores 500**:
  - Verifica que todos los servicios requeridos estén registrados
  - Revisa los logs de la aplicación para mensajes de error detallados

## Monitoreo y Análisis

### Métricas disponibles

- Tiempo de respuesta por endpoint
- Conteo de solicitudes lentas
- Errores con su tiempo de procesamiento
