using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UserManagementAPI.Data;
using UserManagementAPI.Middleware;
using UserManagementAPI.Options;
using Microsoft.OpenApi.Models;
using Microsoft.EntityFrameworkCore.InMemory;
using Swashbuckle.AspNetCore.SwaggerGen;
using Swashbuckle.AspNetCore.SwaggerUI;

var builder = WebApplication.CreateBuilder(args);

// Services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// In-memory DB (replace with real DB later)
builder.Services.AddDbContext<UserDbContext>(opt =>
    opt.UseInMemoryDatabase("UserDb"));

// Optional: standardized error shapes if you also use ProblemDetails elsewhere
builder.Services.AddProblemDetails();

// Bind authentication options (simple token list)
builder.Services.Configure<TokenAuthOptions>(
    builder.Configuration.GetSection("Authentication"));

var app = builder.Build();

// Seed demo data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<UserDbContext>();
    if (!db.Users.Any())
    {
        db.Users.AddRange([
            new() { FirstName = "Ava", LastName = "Nguyen", Email = "ava.nguyen@techhive.local", Department = "HR", IsActive = true },
            new() { FirstName = "Liam", LastName = "Tran",   Email = "liam.tran@techhive.local", Department = "IT", IsActive = true },
            new() { FirstName = "Mia", LastName = "Pham",    Email = "mia.pham@techhive.local",  Department = "Finance", IsActive = false }
        ]);
        await db.SaveChangesAsync();
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// ORDER (per activity requirements):
// 1) Error handling
app.UseMiddleware<SimpleErrorHandlingMiddleware>();

// 2) Authentication (token-based)
app.UseMiddleware<SimpleTokenAuthenticationMiddleware>();

// 3) Logging (logs method, path, status)
app.UseMiddleware<RequestResponseLoggingMiddleware>();

app.MapControllers();

app.Run();