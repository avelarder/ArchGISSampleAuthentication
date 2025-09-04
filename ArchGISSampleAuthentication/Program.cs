using ArchGISSampleAuthentication.Authentication;
using ArchGISSampleAuthentication.Services;
using ArchGISSampleAuthentication.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace ArchGISSampleAuthentication
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllers();
            
            // Configure ArcGIS settings
            builder.Services.Configure<ArcGISConfiguration>(
                builder.Configuration.GetSection(ArcGISConfiguration.SectionName));
            
            // Add HttpClient for ArcGIS API calls
            builder.Services.AddHttpClient<ArcGisTokenHandler>();
            builder.Services.AddHttpClient<ArcGisTokenService>();
            builder.Services.AddHttpClient<ArcGisOAuthService>();
            builder.Services.AddHttpClient<ArcGisAuthenticationHandler>();
            
            // Register ArcGIS authentication services
            builder.Services.AddScoped<IArcGisTokenService, ArcGisTokenService>();
            builder.Services.AddScoped<IArcGisOAuthService, ArcGisOAuthService>();
            builder.Services.AddScoped<IAuthorizationHandler, ArcGisTokenHandler>();
            
            // Configure authentication with a default scheme
            builder.Services.AddAuthentication("ArcGIS")
                .AddScheme<AuthenticationSchemeOptions, ArcGisAuthenticationHandler>("ArcGIS", options => { });
            
            // Configure authorization
            builder.Services.AddAuthorization(options =>
            {
                options.DefaultPolicy = new AuthorizationPolicyBuilder("ArcGIS")
                    .RequireAuthenticatedUser()
                    .Build();
                    
                options.AddPolicy("ArcGisPolicy", policy =>
                    policy.Requirements.Add(new ArcGisRequirement()));
            });

            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(c =>
            {
                c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Description = "ArcGIS token authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
                    Name = "Authorization",
                    In = Microsoft.OpenApi.Models.ParameterLocation.Header,
                    Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
                    Scheme = "Bearer"
                });

                c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement()
                {
                    {
                        new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                        {
                            Reference = new Microsoft.OpenApi.Models.OpenApiReference
                            {
                                Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            },
                            Scheme = "oauth2",
                            Name = "Bearer",
                            In = Microsoft.OpenApi.Models.ParameterLocation.Header,
                        },
                        new List<string>()
                    }
                });
            });

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }
    }
}
