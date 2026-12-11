using AdminBackend.Data;
using AdminBackend.Services;
using Fsp.Admin.Grpc;
using Npgsql;

// Admin backend service (C#, ASP.NET Core) – see the architecture diagram:
//   Admin website --REST--> Admin backend --gRPC--> Parking application server (Java)
//                           Admin backend --SQL---> Admin database (PostgreSQL)

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpContextAccessor();

// gRPC client of the Parking application server (server-to-server communication).
var parkingServerAddress = new Uri(builder.Configuration["ParkingServer:Address"] ?? "http://localhost:9095");
builder.Services.AddGrpcClient<ParkingAdmin.ParkingAdminClient>(o => o.Address = parkingServerAddress);

// Admin database (own PostgreSQL database, not the Parking Facility Database).
string adminDb = builder.Configuration.GetConnectionString("AdminDb")
    ?? "Host=localhost;Port=5432;Database=fsp_admin;Username=postgres;Password=postgres";
// All admin tables are in one schema (default "admin"): a separate database locally (fsp_admin),
// or just a separate schema when only one hosted database (e.g. Supabase) is available.
string adminSchema = builder.Configuration["AdminDb:Schema"] ?? "admin";
var adminDbBuilder = new NpgsqlConnectionStringBuilder(adminDb) { SearchPath = adminSchema };
builder.Services.AddSingleton(NpgsqlDataSource.Create(adminDbBuilder.ConnectionString));
builder.Services.AddSingleton(sp => new AdminDatabase(
    sp.GetRequiredService<NpgsqlDataSource>(), adminDb, adminSchema, sp.GetRequiredService<ILogger<AdminDatabase>>()));
builder.Services.AddScoped<AdminAccountRepository>();
builder.Services.AddScoped<AuditLogRepository>();

var app = builder.Build();

await app.Services.GetRequiredService<AdminDatabase>().InitializeAsync(app.Configuration);

app.UseMiddleware<GrpcErrorMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();
