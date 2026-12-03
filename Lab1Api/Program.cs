using FluentValidation;
using Lab1Api.Data;
using Lab1Api.Options;
using Lab1Api.Repositories;
using Lab1Api.Validators;
using Microsoft.EntityFrameworkCore;
using SharpGrip.FluentValidation.AutoValidation.Mvc.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
{
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 1. Configuration (Options pattern)
builder.Services.Configure<GameCatalogOptions>(
    builder.Configuration.GetSection("GameCatalog"));

// 2. In-memory caching
builder.Services.AddMemoryCache();

// 3. Database & Repositories (DI)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=gamecatalog.db";
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddRepositories();

// 4. FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<GameInputDtoValidator>();
builder.Services.AddFluentValidationAutoValidation();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (await dbContext.Database.EnsureCreatedAsync())
    {
        await DbInitializer.SeedAsync(dbContext);
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();

app.Run();