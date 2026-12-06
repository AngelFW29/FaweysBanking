using Microsoft.OpenApi.Models;

namespace FaweysBankingApi.Extensions
{
    public static class ServiceExtension
    {
        public static void AddSwaggerExtension(this IServiceCollection services)
        {
            services.AddSwaggerGen(options =>
            {
                foreach (var xmlFile in Directory.GetFiles(
                    AppContext.BaseDirectory, "FaweysBanking*.xml", SearchOption.TopDirectoryOnly))
                {
                    options.IncludeXmlComments(xmlFile);
                }

                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "Faweys Banking API",
                    Version = "v1",
                    Description = "API de administración de usuarios, préstamos, tarjetas, cuentas de ahorro y comercios, " +
                                  "y procesador de pagos Hermes Pay."
                });

                options.DescribeAllParametersInCamelCase();

                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Ingrese únicamente el token JWT. Swagger agrega el prefijo 'Bearer'."
                });

                options.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        Array.Empty<string>()
                    }
                });
            });
        }
    }
}