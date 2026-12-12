using AdminBackend.Services;
using Fsp.Data.Grpc;

// Admin backend = application tier for the admin website (Blazor).
// The website calls this REST API; this backend calls the Data Service over gRPC.
// It has no database connection of its own.

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// gRPC clients for the Data Service (server-to-server communication).
var dataServiceAddress = new Uri(builder.Configuration["DataService:Address"] ?? "http://localhost:5100");
builder.Services.AddGrpcClient<UserData.UserDataClient>(o => o.Address = dataServiceAddress);
builder.Services.AddGrpcClient<FacilityData.FacilityDataClient>(o => o.Address = dataServiceAddress);
builder.Services.AddGrpcClient<SpotData.SpotDataClient>(o => o.Address = dataServiceAddress);

var app = builder.Build();

app.UseMiddleware<GrpcErrorMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();
