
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
