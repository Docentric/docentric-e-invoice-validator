using System.Reflection;

using Docentric.EInvoice.Validator.RestServer.Configuration;
using Docentric.EInvoice.Validator.RestServer.Endpoints;
using Docentric.EInvoice.Validator.RestServer.Services;

using JavaService = Docentric.EInvoice.Validator.RestServer.Services.JavaService;

string appTitle = Assembly
    .GetEntryAssembly()?
    .GetCustomAttribute<AssemblyTitleAttribute>()?
    .Title ?? Constants.Application.DefaultTitle;


WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi(Constants.OpenApi.Version, options =>
{
    options.OpenApiVersion = Microsoft.OpenApi.OpenApiSpecVersion.OpenApi3_0;
});

// Add Request Timeout services
builder.Services.AddRequestTimeouts(options =>
{
    options.DefaultPolicy = new Microsoft.AspNetCore.Http.Timeouts.RequestTimeoutPolicy
    {
        Timeout = Constants.RequestTimeouts.DefaultTimeout,
        TimeoutStatusCode = StatusCodes.Status408RequestTimeout
    };

    // A named policy does not use the status code of the default policy. Without TimeoutStatusCode the
    // middleware returns 504, so the status code must be set here as well.
    options.AddPolicy(Constants.RequestTimeouts.LongRunningPolicy, new Microsoft.AspNetCore.Http.Timeouts.RequestTimeoutPolicy
    {
        Timeout = Constants.RequestTimeouts.LongRunning,
        TimeoutStatusCode = StatusCodes.Status408RequestTimeout
    });
});

// Define CORS for development only
builder.Services.AddCors(options =>
{
    options.AddPolicy("DevSpa", policy =>
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// A wrong value stops the server at startup, not at the first request that starts Java.
builder.Services.AddOptions<MustangCliOptions>()
    .BindConfiguration(MustangCliOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton<JavaService>();
builder.Services.AddSingleton<MustangCliService>();

// Warm-up: loads the JVM and jar into the OS file cache so the first real request is not slow.
builder.Services.AddHostedService<MustangWarmUpService>();

// Binding failures (for example a wrong content type) must return a status code in all environments.
// The status code pages middleware then adds the JSON error body.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

WebApplication app = builder.Build();

// Configure for reverse proxy scenarios (Azure App Service, nginx, etc.)
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor |
                       Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto
});

// Unhandled exceptions return a JSON error without exception details in all environments.
app.UseExceptionHandler(exceptionHandlerApp => exceptionHandlerApp.Run(ApiResults.WriteStatusCodeErrorAsync));

// Add a JSON error body to API responses that have an error status code but no body (404, 405, 408, 413, 415).
app.UseStatusCodePages(statusCodeContext =>
    statusCodeContext.HttpContext.Request.Path.StartsWithSegments("/api")
        ? ApiResults.WriteStatusCodeErrorAsync(statusCodeContext.HttpContext)
        : Task.CompletedTask);

// HTTPS redirection is off by default, because the Kestrel endpoints and the Docker image use HTTP only.
// Enable it with Https:UseRedirection when the server has an HTTPS endpoint.
if (app.Configuration.GetValue<bool>("Https:UseRedirection"))
{
    if (!app.Environment.IsDevelopment())
    {
        app.UseHsts();
    }
    app.UseHttpsRedirection();
}

// Register Swagger / ReDoc middlewares
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint(Constants.OpenApi.V1UriSuffix, $"{appTitle} API {Constants.OpenApi.Version}");
    options.RoutePrefix = "api/docs/swagger";
});
app.UseReDoc(options =>
{
    options.SpecUrl = Constants.OpenApi.V1UriSuffix;
    options.RoutePrefix = "api/docs/redoc";
});

// Serve the built SPA from wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRouting();

if (app.Environment.IsDevelopment())
{
    app.UseCors("DevSpa");
}

// Request timeouts need the endpoint metadata, so this middleware must come after UseRouting.
app.UseRequestTimeouts();

// API endpoints registrations
app.MapApiEndpoints();

// Map OpenAPI endpoints from separate class
app.MapOpenApi(Constants.OpenApi.V1UriSuffix);

// Fallback to index.html for client routes only. Unknown /api routes must return 404 and wrong HTTP methods 405.
// The regex is on the first segment parameter (not on the catch-all), so routing does not add the fallback
// to the /api literal routes. If the fallback were a candidate there, routing would not return 405.
const string clientRouteFirstSegment = "{first:regex(^(?!api$))";
app.MapFallbackToFile(clientRouteFirstSegment + ":nonfile}", "index.html");
app.MapFallbackToFile(clientRouteFirstSegment + "}/{**path:nonfile}", "index.html");

app.Run();
