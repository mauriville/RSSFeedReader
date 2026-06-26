using RSSFeedReader.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

builder.Services.AddCors(options =>
    options.AddPolicy("FrontendPolicy", policy =>
        policy.WithOrigins("http://localhost:5213")
              .AllowAnyHeader()
              .AllowAnyMethod()));

builder.Services.AddSingleton<SubscriptionService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseCors("FrontendPolicy");

app.MapControllers();

app.Run();
