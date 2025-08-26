using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Add Swagger and memory cache
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    // Define the Swagger document
    c.SwaggerDoc("v1", new() { Title = "User API", Version = "v1" });

    // Add JWT Bearer authentication to Swagger
    c.AddSecurityDefinition("Bearer", new()
    {
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter 'Bearer {your_token}' in the field below."
    });

    // Require the Bearer token for all endpoints
    c.AddSecurityRequirement(new()
    {
        {
            new() { Reference = new() { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddMemoryCache();

var app = builder.Build();

// Enable Swagger in development
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// ==========================================
// 1. Error Handling Middleware (first)
// ==========================================
app.Use(async (context, next) =>
{
    try
    {
        await next.Invoke();
    }
    catch (Exception)
    {
        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/json";

        var errorResponse = new { error = "Internal server error." };
        var json = JsonSerializer.Serialize(errorResponse);

        await context.Response.WriteAsync(json);
    }
});

// ==========================================
// 2. Authentication Middleware (second)
// ==========================================
app.Use(async (context, next) =>
{
    var path = context.Request.Path.HasValue ? context.Request.Path.Value : string.Empty;

    // Skip authentication for Swagger and root
    if (path.StartsWith("/swagger") || path == "/" || path == "/favicon.ico")
    {
        await next.Invoke();
        return;
    }

    if (!context.Request.Headers.TryGetValue("Authorization", out var token))
    {
        context.Response.StatusCode = 401;
        await context.Response.WriteAsync("Missing Authorization header");
        return;
    }

    const string validToken = "Bearer my-secure-token";

    if (!token.Equals(validToken))
    {
        context.Response.StatusCode = 401;
        await context.Response.WriteAsync("Invalid token");
        return;
    }

    await next.Invoke();
});

// ==========================================
// 3. Logging Middleware (last)
// ==========================================
app.Use(async (context, next) =>
{
    await next.Invoke();

    var method = context.Request.Method;
    var path = context.Request.Path;
    var statusCode = context.Response.StatusCode;

    Console.WriteLine($"[LOG] {method} {path} => {statusCode}");
});

// ==========================================
// Mock user data
// ==========================================
var users = new List<User>
{
    new User { Id = 1, Name = "Alice Dupont" },
    new User { Id = 2, Name = "Bob Martin" },
    new User { Id = 3, Name = "Charlie Durand" }
};

// ==========================================
// GET /users - Retrieve all users
// ==========================================
app.MapGet("/users", (IMemoryCache cache) =>
{
    const string cacheKey = "userList";

    if (!cache.TryGetValue(cacheKey, out List<User>? cachedUsers))
    {
        cachedUsers = users.ToList();
        var options = new MemoryCacheEntryOptions().SetSlidingExpiration(TimeSpan.FromSeconds(30));
        cache.Set(cacheKey, cachedUsers, options);
    }

    return Results.Ok(cachedUsers);
})
.WithName("GetAllUsers")
.WithTags("Users");

// ==========================================
// GET /users/{id} - Retrieve user by ID
// ==========================================
app.MapGet("/users/{id}", (int id) =>
{
    var user = users.FirstOrDefault(u => u.Id == id);
    return user is not null ? Results.Ok(user) : Results.NotFound($"User with ID {id} not found.");
})
.WithName("GetUserById")
.WithTags("Users");

// ==========================================
// POST /users - Add new user
// ==========================================
app.MapPost("/users", (User newUser) =>
{
    newUser.Id = users.Any() ? users.Max(u => u.Id) + 1 : 1;
    users.Add(newUser);
    return Results.Created($"/users/{newUser.Id}", newUser);
})
.WithName("CreateUser")
.WithTags("Users");

// ==========================================
// PUT /users/{id} - Update user name
// ==========================================
app.MapPut("/users/{id}", (int id, User updatedUser) =>
{
    var user = users.FirstOrDefault(u => u.Id == id);
    if (user is null)
        return Results.NotFound($"User with ID {id} not found.");

    user.Name = updatedUser.Name;
    return Results.Ok(user);
})
.WithName("UpdateUser")
.WithTags("Users");

// ==========================================
// DELETE /users/{id} - Remove user
// ==========================================
app.MapDelete("/users/{id}", (int id) =>
{
    var user = users.FirstOrDefault(u => u.Id == id);
    if (user is null)
        return Results.NotFound($"User with ID {id} not found.");

    users.Remove(user);
    return Results.NoContent();
})
.WithName("DeleteUser")
.WithTags("Users");

app.Run();

// ==========================================
// User class definition
// ==========================================
public class User
{
    public required int Id { get; set; }
    public required string Name { get; set; }
}
