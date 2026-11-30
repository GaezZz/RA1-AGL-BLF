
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


            // Selección del modo de persistencia desde appsettings.json
            var modoPersistencia = builder.Configuration["DatasetSettings:Persistencia"] ?? "DataSet";

            if (modoPersistencia.Equals("EntityFramework", StringComparison.OrdinalIgnoreCase))
            {
                // Aquí registrarás EfContratoRepository cuando lo tengas creado:
                // builder.Services.AddScoped<IContratoRepository, EfContratoRepository>();
                throw new InvalidOperationException("La persistencia 'EntityFramework' aún no está implementada.");
            }
            else
            {
                builder.Services.AddSingleton<IContratoRepository, DataSetContratoRepository>();
            }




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
