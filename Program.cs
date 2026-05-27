using Microsoft.EntityFrameworkCore;
using Organize.Data;

namespace Organize
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers();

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

            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }
    }
}