var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Server-to-server connection to the API gateway
builder.Services.AddHttpClient("Gateway", client =>
    client.BaseAddress = new Uri(builder.Configuration["GatewayUrl"] ?? "http://localhost:5266/"));

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.Run();