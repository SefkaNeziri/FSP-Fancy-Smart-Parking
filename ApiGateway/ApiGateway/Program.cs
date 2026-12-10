using ApiGateway.Services;

// API Gateway: the single entry point for the three applications.
//   Driver desktop app  -> /api/driver/...  -> Java driver-service (database)
//   Staff mobile app    -> /api/staff/...   -> Java staff backend (database)
//   Admin website       -> /api/users, /api/prices, /api/parking-spots, /api/admin/...
//                                           -> Java driver-service admin endpoints (database)
// The addresses of the backends are in appsettings.json ("Backends").

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddHttpClient<BackendClient>(client => client.Timeout = TimeSpan.FromSeconds(10));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// No HTTPS redirect: the apps call the gateway over plain HTTP on port 5266
// (a redirect to HTTPS would break the JavaFX and Android clients).

app.MapControllers();

app.Run();
