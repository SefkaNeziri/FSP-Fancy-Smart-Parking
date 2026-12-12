using ApiGateway.Grpc.Admin;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Server-to-server connection to the API gateway over gRPC
builder.Services.AddGrpcClient<AdminService.AdminServiceClient>(options =>
    options.Address = new Uri(builder.Configuration["GatewayGrpcUrl"] ?? "http://localhost:5267"));

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.Run();