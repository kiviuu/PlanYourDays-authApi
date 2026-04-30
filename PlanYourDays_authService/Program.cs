using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using PlanYourDays_authService.Models.Request;
using PlanYourDays_authService.Models.Request.Validators;
using PlanYourDays_authService.Services;
using Serilog;
using Hangfire;
using Hangfire.Mongo;
using Hangfire.Mongo.Migration.Strategies;
using Hangfire.Mongo.Migration.Strategies.Backup;

namespace PlanYourDays_authService
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            var mongoOptions = builder.Configuration.GetSection("MongoOptions").Get<Models.MongoOptions>();
            builder.Services.AddAuthorization();
            builder.Services.Configure<Models.MongoOptions>(builder.Configuration.GetSection("MongoOptions"));
            builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("JwtOptions"));
            builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<JwtOptions>>().Value);
            builder.Services.Configure<PasswordRequairments>(builder.Configuration.GetSection("PasswordRequairments"));
            builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<PasswordRequairments>>().Value);

            builder.Services.AddSingleton<IMongoClient>(sp =>
            {
               var options = sp.GetRequiredService<IOptions<Models.MongoOptions>>().Value;
                return new MongoClient(options.ConnectionString);
            });
            builder.Services.AddSingleton<IMongoDatabase>(sp =>
            {
                var options = sp.GetRequiredService<IOptions<Models.MongoOptions>>().Value;
                var client = sp.GetRequiredService<IMongoClient>();
                return client.GetDatabase(options.DatabaseName);
            });
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(opt =>
                {
                    JwtOptions jwtOptions = builder.Configuration.GetSection("JwtOptions").Get<JwtOptions>()!;
                    opt.Authority = jwtOptions.Authority;
                    opt.Audience = jwtOptions.Audience;
                    opt.RequireHttpsMetadata = false;
                    opt.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
                    {
                        ValidateAudience = true,
                        ValidateIssuer = true,
                        ValidateIssuerSigningKey = true,
                        ValidAudience = jwtOptions.Audience,
                        ValidIssuer = jwtOptions.Issuer,
                        ValidateLifetime = true,
                        RoleClaimType = ClaimTypes.Role,
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Convert.FromBase64String(jwtOptions.SecretKey))
                    };
                });

            builder.Services.AddScoped<IUserRepository, UserRepository>();
            builder.Services.AddScoped<IAuthTokenRepository, AuthTokenRepository>();
            builder.Services.AddSingleton<IJwtService, JwtService>();
            builder.Services.AddScoped<IUserService, UserService>();

            //validators
            builder.Services.AddScoped<IValidator<RegisterModel>, RegisterModelRequestValidator>();
            builder.Services.AddScoped<IValidator<LoginModel>, LoginModelRequestValidator>();
            builder.Services.AddScoped<IValidator<RefreshModel>, RefreshModelValidator>();
            builder.Services.AddScoped<IValidator<UpdateModel>, UpdateModelRequestValidator>();
            builder.Services.AddScoped<IValidator<UpdateRoleModel>, UpdateRoleModelRequestValidator>();
            builder.Services.AddScoped<IValidator<UpdateTierModel>, UpdateTierModelRequestValidator>();

            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();
            builder.Host.UseSerilog( (context, services, config) =>
            {
                config.ReadFrom.Configuration(context.Configuration)
                    .ReadFrom.Services(services)
                    .Enrich.FromLogContext();
            } );

            //background processing
            builder.Services.AddHangfire(
                    cfg => cfg.SetDataCompatibilityLevel(CompatibilityLevel.Version_180)    // hangfire engine version
                        .UseSimpleAssemblyNameTypeSerializer()
                        .UseRecommendedSerializerSettings() // secured and efficient settings for arguments serialization (JSON) (objects used in executed methods)
                        .UseMongoStorage(mongoOptions.ConnectionString, mongoOptions.DatabaseName, new MongoStorageOptions
                        {
                            MigrationOptions = new MongoMigrationOptions
                            {
                                MigrationStrategy = new MigrateMongoMigrationStrategy(),
                                BackupStrategy = new CollectionMongoBackupStrategy()
                            },
                            CheckQueuedJobsStrategy = CheckQueuedJobsStrategy.TailNotificationsCollection // use Capped Collections and cursors in MongoDB -> almost real-time hangfire task execution (standard was 15 seconds cycle)
                        })
                );
            builder.Services.AddHangfireServer();


            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy("Member", p => p.RequireRole("Member", "Admin", "Moderator"));
                options.AddPolicy("AdminOnly", p => p.RequireRole("Admin"));
                options.AddPolicy("AdminOrModerator", p => p.RequireRole("Admin", "Moderator"));
            });


            var app = builder.Build();

            app.UseSerilogRequestLogging(options =>
            {
                options.MessageTemplate =
                    "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
            });


            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseHangfireDashboard("/hangfire", new DashboardOptions
            {
                Authorization = new[] {new HangfireDashboardAuthorizationFilter()}
            });
            RecurringJob.AddOrUpdate<IAuthTokenRepository>("cleanup-expired-refreshtokens", rep => rep.DeleteExpiredAsync(DateTime.UtcNow), Cron.Daily);

            // idx
            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                try
                {
                    IUserRepository userRepository = services.GetRequiredService<IUserRepository>();
                    IAuthTokenRepository authTokenRepository = services.GetRequiredService<IAuthTokenRepository>();
                    await userRepository.InitIndexesAsync();
                    await authTokenRepository.InitIndexesAsync();
                    Log.Information("Indexes initialized successfully.");
                }
                catch (Exception ex)
                {
                    Log.Error($"Error during indexes initialization with message=\"{ex.Message}\"");
                }

            }


            app.Run();
        }
    }
}
