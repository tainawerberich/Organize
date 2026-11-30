using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Organize.Data;
using Organize.Services;

namespace Organize
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers();
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("Frontend", policy =>
                {
                    policy
                        .WithOrigins(
                            (builder.Configuration["Cors:Origins"] ?? "http://localhost:5173")
                                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                        .AllowAnyHeader()
                        .AllowAnyMethod();
                });
            });

            // Register AuthService
            builder.Services.AddScoped<IAuthService, AuthService>();

            // Configure JWT Authentication
            var jwtSecret = builder.Configuration["Jwt:SecretKey"];
            if (string.IsNullOrEmpty(jwtSecret) || jwtSecret.Length < 32)
            {
                jwtSecret = "ThisIsAVeryLongSecretKeyFor256BitHmac!"; // Fallback for development
                Console.WriteLine("⚠️  WARNING: Using default JWT secret. Set 'Jwt:SecretKey' in appsettings.json for production!");
            }

            var key = Encoding.ASCII.GetBytes(jwtSecret);
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = true,
                    ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "Organize",
                    ValidateAudience = true,
                    ValidAudience = builder.Configuration["Jwt:Audience"] ?? "OrganizeUsers",
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };
            });

            builder.Services.AddAuthorization();

            // Configure EF Core with MySQL (Pomelo)
            var connection = builder.Configuration.GetConnectionString("DefaultConnection");

            if (!string.IsNullOrEmpty(connection))
            {
                builder.Services.AddDbContext<AppDbContext>(options =>
                    options.UseMySql(
                        connection,
                        new MySqlServerVersion(new Version(8, 0, 36))
                    ));
            }

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                try
                {
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    db.Database.Migrate();
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.Message);
                }
            }

            app.UseSwagger();
            app.UseSwaggerUI();

            app.UseHttpsRedirection();

            app.UseCors("Frontend");

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }
    }
}