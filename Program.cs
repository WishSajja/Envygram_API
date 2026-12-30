using CloudinaryDotNet;
using Envygram_API.Data;
using Envygram_API.Hubs;
using Envygram_API.Idempotency;
using Envygram_API.models;
using Envygram_API.Repositories.Implementations;
using Envygram_API.Repositories.Interfaces;
using Envygram_API.services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

// register signalR
builder.Services.AddSignalR();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();



// register the cloudinary image upload client
builder.Services.AddSingleton<Cloudinary>(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();

    var account = new Account(
        configuration["Cloudinary:CloudName"],
        configuration["Cloudinary:ApiKey"],
        configuration["Cloudinary:ApiSecret"]
    );

    return new Cloudinary(account);
});



// register the cloudinary image upload service
builder.Services.AddScoped<ICloudinaryService, CloudinaryService>();

// Add the database context to the services container
builder.Services.AddDbContext<EnvygramDbContext>(options => {
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("EnvygramData")
    );
    options.LogTo(
       Console.WriteLine,
       LogLevel.Information);
});

builder.Services.AddScoped<IPostRepository, PostRepository>();
builder.Services.AddScoped<ICommentRepository, CommentRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();


builder.Services
    .AddIdentityApiEndpoints<User>(options =>
    {
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<EnvygramDbContext>();

// registering the IdempotencyService
builder.Services.AddScoped<
    IIdempotencyService,
    IdempotencyService>();

builder.Services.AddAuthorization();

// Add CORS policy to allow requests from the React app
builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactApp", policy =>
    {
        policy.WithOrigins("http://192.168.1.91:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});
builder.WebHost.UseUrls("http://0.0.0");
var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    // Create the default roles first
    await RoleSeeder.SeedRolesAsync(scope.ServiceProvider);

    // Promote the configured account to Admin
    await AdminSeeder.SeedAdminAsync(
        scope.ServiceProvider,
        app.Configuration
    );
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}



app.UseCors("ReactApp");

app.UseHttpsRedirection();


// Read SignalR's access_token query parameter
// and pass it to Identity bearer authentication.
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/hubs/chat"))
    {
        var accessToken = context.Request.Query["access_token"].ToString();

        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            context.Request.Headers.Authorization =
                $"Bearer {accessToken}";
        }
    }

    await next();
});

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.MapHub<ChatHub>("/hubs/chat");

app.Run();
