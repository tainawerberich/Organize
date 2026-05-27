
using Microsoft.EntityFrameworkCore;
using Organize.Data;

namespace Organize
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.

            builder.Services.AddControllers();
            // Configure EF Core with MySQL (Pomelo)
            var connection = builder.Configuration.GetConnectionString("DefaultConnection");
            if (!string.IsNullOrEmpty(connection))
            {
                builder.Services.AddDbContext<Data.AppDbContext>(options =>
                    options.UseMySql(connection, ServerVersion.AutoDetect(connection)));
            }
            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            var app = builder.Build();

            // Apply pending EF Core migrations at startup (if any)
            using (var scope = app.Services.CreateScope())
            {
                try
                {
                    var db = scope.ServiceProvider.GetRequiredService<Data.AppDbContext>();
                    db.Database.Migrate();
                }
                catch
                {
                    // Migration failures should be handled in deployment pipeline/logs.
                }
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseAuthorization();


            app.MapControllers();

            app.Run();
        }
    }
}
