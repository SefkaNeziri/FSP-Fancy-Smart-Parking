using DataService.Data;
using DataService.Services;
using Npgsql;

// Data Service = the data tier of the 3-tier architecture.
// It is the only component with a database connection. The Java application server and the
// C# Admin backend call it over gRPC (contract: proto/parking_data.proto).

var builder = WebApplication.CreateBuilder(args);

// Connection string: appsettings.json for a local database. For Supabase set the environment
// variable ConnectionStrings__Parking or use "dotnet user-secrets" (never commit passwords).
string connectionString = builder.Configuration.GetConnectionString("Parking")
    ?? throw new InvalidOperationException("Missing connection string 'ConnectionStrings:Parking'.");

builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));

// Repositories: one per table / aggregate, plain SQL through Npgsql.
builder.Services.AddSingleton<UserRepository>();
builder.Services.AddSingleton<VehicleRepository>();
builder.Services.AddSingleton<FacilityRepository>();
builder.Services.AddSingleton<SpotRepository>();
builder.Services.AddSingleton<ReservationRepository>();
builder.Services.AddSingleton<PaymentRepository>();
builder.Services.AddSingleton<NotificationRepository>();
builder.Services.AddSingleton<IllegalParkingRepository>();

// gRPC, with one interceptor that turns exceptions into gRPC status codes.
builder.Services.AddGrpc(options => options.Interceptors.Add<ExceptionInterceptor>());

var app = builder.Build();

app.MapGrpcService<UserDataService>();
app.MapGrpcService<VehicleDataService>();
app.MapGrpcService<FacilityDataService>();
app.MapGrpcService<SpotDataService>();
app.MapGrpcService<ReservationDataService>();
app.MapGrpcService<PaymentDataService>();
app.MapGrpcService<NotificationDataService>();
app.MapGrpcService<IllegalParkingDataService>();

app.Run();
