
using Microsoft.EntityFrameworkCore; //para usar el entity y tener el mysql
using NFL.API.Data;
using NFL.API.Repositories;

//parte del jwt, acceso mediante clave
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

//me faltaba la parte de options, no vale con ponerlo en el settings
using NFL.API.Options;
using Microsoft.Extensions.Options;
using NFL.API.MCPClient;

namespace NFL.API.Repositories
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // configuraciones usando options
            builder.Services.Configure<DatasetSettings>(
                builder.Configuration.GetSection("DatasetSettings"));

            builder.Services.Configure<McpSettings>(
                builder.Configuration.GetSection("MCP"));

            builder.Services.Configure<DatabaseSettings>(options =>
            {
                options.DefaultConnection = builder.Configuration.GetConnectionString("DefaultConnection") ?? "";
            });


            // Add services to the container.
            builder.Services.AddControllers();

            //Configuracion para autenticar jwt
            var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Falta la clave JWT.");

            var key = Encoding.ASCII.GetBytes(jwtKey);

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

                    ValidateIssuer = false,
                    ValidateAudience = false,

                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };
            });

            // Configuración de Swagger
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();


            // Configurar Entity Framework
            builder.Services.AddDbContext<NflDbContext>((serviceProvider, options) =>
            {
                var databaseOptions = serviceProvider
                    .GetRequiredService<IOptions<DatabaseSettings>>().Value;

                options.UseMySQL(databaseOptions.DefaultConnection);
            });

            // Registrar repositorios
            builder.Services.AddSingleton<DataSetContratoRepository>();
            builder.Services.AddScoped<EfContratoRepository>();

            // Registrar el enrutador de la ia
            builder.Services.AddScoped<EnrutadorLLM>();


            builder.Services.AddScoped<IContratoRepository>(serviceProvider =>
            {
                var settings = serviceProvider
                    .GetRequiredService<IOptions<DatasetSettings>>().Value;

                if (settings.Persistencia.Equals(
                    "EntityFramework", StringComparison.OrdinalIgnoreCase))
                {
                    return serviceProvider.GetRequiredService<EfContratoRepository>();
                }

                return serviceProvider.GetRequiredService<DataSetContratoRepository>();
            });




            var app = builder.Build(); //contruccion de la app


            // Consultamos el modo de persistencia mediante Options
            var datasetOptions = app.Services
                .GetRequiredService<IOptions<DatasetSettings>>().Value;

            if (datasetOptions.Persistencia.Equals(
                "EntityFramework", StringComparison.OrdinalIgnoreCase))
            {
                using var scope = app.Services.CreateScope();

                var db = scope.ServiceProvider
                    .GetRequiredService<NflDbContext>();

                db.Database.Migrate();
            }



            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            // miramos quien hace la petición
            app.UseAuthentication();

            // y comprobamos si tiene permiso para acceder
            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }
    }
}
