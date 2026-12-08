
using Microsoft.EntityFrameworkCore; //para usar el entity y tener el mysql
using NFL.API.Data;
using NFL.API.Repositories;

namespace NFL.API.Repositories
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllers();

            // Configuración de Swagger
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();


            // Selección del modo de persistencia desde el appsettings.json
            var modoPersistencia = builder.Configuration["DatasetSettings:Persistencia"] ?? "DataSet";

            if (modoPersistencia.Equals("EntityFramework", StringComparison.OrdinalIgnoreCase))
            {
                var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                    ?? throw new InvalidOperationException("Falta la cadena de conexión 'DefaultConnection'.");

                builder.Services.AddDbContext<NflDbContext>(options => options.UseMySQL(connectionString));

                builder.Services.AddScoped<IContratoRepository, EfContratoRepository>();

                // Registrar también el repositorio dataset para importar sus datos a myysql
                builder.Services.AddSingleton<DataSetContratoRepository>();
            }
            else
            {
                builder.Services.AddSingleton<IContratoRepository, DataSetContratoRepository>();
            }




            var app = builder.Build();

            // Crea la base de datos y la tabla Contratos automáticamente si al elegir entityframework
            if (modoPersistencia.Equals("EntityFramework", StringComparison.OrdinalIgnoreCase))
            {
                using var scope = app.Services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<NflDbContext>();
                db.Database.Migrate(); //para hacer las migraciones por si metemos una columna nueva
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
