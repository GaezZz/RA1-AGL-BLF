
using Microsoft.EntityFrameworkCore; //para usar el entity y tener el mysql
using NFL.API.Data;
using NFL.API.Repositories;

//parte del jwt, acceso mediante clave
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace NFL.API.Repositories
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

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

            // miramos quien hace la petición
            app.UseAuthentication();

            // y comprobamos si tiene permiso para acceder
            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }
    }
}
