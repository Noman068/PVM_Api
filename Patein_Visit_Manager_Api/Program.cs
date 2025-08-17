using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using Patein_Visit_Manager_Api.Authorization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
	c.SwaggerDoc("v1", new OpenApiInfo { Title = "Patient Visit Manager API", Version = "v1" });
	c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
	{
		Description = "JWT Authorization header using the Bearer scheme. Example: 'Bearer {token}'",
		Name = "Authorization",
		In = ParameterLocation.Header,
		Type = SecuritySchemeType.Http,
		Scheme = "bearer",
		BearerFormat = "JWT"
	});
	c.AddSecurityRequirement(new OpenApiSecurityRequirement
	{
		{
			new OpenApiSecurityScheme
			{
				Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
			},
			new string[] {}
		}
	});
});

// Connection factory for ADO.NET
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddSingleton<Patein_Visit_Manager_Api.Data.ISqlConnectionFactory>(
	sp => new Patein_Visit_Manager_Api.Data.SqlConnectionFactory(connectionString!)
);

// Repositories
builder.Services.AddScoped<Patein_Visit_Manager_Api.Repositories.Interfaces.IPatientRepository,
	Patein_Visit_Manager_Api.Repositories.Implementations.PatientRepository>();
builder.Services.AddScoped<Patein_Visit_Manager_Api.Repositories.Interfaces.IAuthRepository,
	Patein_Visit_Manager_Api.Repositories.Implementations.AuthRepository>();
builder.Services.AddScoped<Patein_Visit_Manager_Api.Repositories.Interfaces.IDoctorRepository,
	Patein_Visit_Manager_Api.Repositories.Implementations.DoctorRepository>();
builder.Services.AddScoped<Patein_Visit_Manager_Api.Repositories.Interfaces.IVisitRepository,
	Patein_Visit_Manager_Api.Repositories.Implementations.VisitRepository>();
builder.Services.AddScoped<Patein_Visit_Manager_Api.Repositories.Interfaces.IFeeRepository,
	Patein_Visit_Manager_Api.Repositories.Implementations.FeeRepository>();
builder.Services.AddScoped<Patein_Visit_Manager_Api.Repositories.Interfaces.IActivityRepository,
	Patein_Visit_Manager_Api.Repositories.Implementations.ActivityRepository>();

// Auth service
builder.Services.AddScoped<Patein_Visit_Manager_Api.Services.IAuthService,
	Patein_Visit_Manager_Api.Services.AuthService>();

// Activity logging service
builder.Services.AddScoped<Patein_Visit_Manager_Api.Services.IActivityLogService,
	Patein_Visit_Manager_Api.Services.ActivityLogService>();

// Authentication & Authorization
var jwtKey = builder.Configuration["Jwt:Key"]!;
var jwtIssuer = builder.Configuration["Jwt:Issuer"]!;
var jwtAudience = builder.Configuration["Jwt:Audience"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
	.AddJwtBearer(options =>
	{
		options.TokenValidationParameters = new TokenValidationParameters
		{
			ValidateIssuer = true,
			ValidateAudience = true,
			ValidateIssuerSigningKey = true,
			ValidateLifetime = true,
			ValidIssuer = jwtIssuer,
			ValidAudience = jwtAudience,
			IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
		};
	});
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    options.AddPolicy("Visits.Create", p => p.Requirements.Add(new PermissionRequirement("Visits.Create")));
    options.AddPolicy("Visits.Update", p => p.Requirements.Add(new PermissionRequirement("Visits.Update")));
    options.AddPolicy("Visits.Delete", p => p.Requirements.Add(new PermissionRequirement("Visits.Delete")));
    options.AddPolicy("Visits.Read", p => p.Requirements.Add(new PermissionRequirement("Visits.Read")));
    options.AddPolicy("Patients.Create", p => p.Requirements.Add(new PermissionRequirement("Patients.Create")));
    options.AddPolicy("Patients.Update", p => p.Requirements.Add(new PermissionRequirement("Patients.Update")));
    options.AddPolicy("Patients.Delete", p => p.Requirements.Add(new PermissionRequirement("Patients.Delete")));
    options.AddPolicy("Patients.Read", p => p.Requirements.Add(new PermissionRequirement("Patients.Read")));
    options.AddPolicy("Doctors.Create", p => p.Requirements.Add(new PermissionRequirement("Doctors.Create")));
    options.AddPolicy("Doctors.Update", p => p.Requirements.Add(new PermissionRequirement("Doctors.Update")));
    options.AddPolicy("Doctors.Delete", p => p.Requirements.Add(new PermissionRequirement("Doctors.Delete")));
    options.AddPolicy("Doctors.Read", p => p.Requirements.Add(new PermissionRequirement("Doctors.Read")));
    options.AddPolicy("Fees.Read", p => p.Requirements.Add(new PermissionRequirement("Fees.Read")));
    options.AddPolicy("Activity.Read", p => p.Requirements.Add(new PermissionRequirement("Activity.Read")));
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IAuthorizationHandler, PermissionHandler>();

var app = builder.Build();

// Initialize database (create DB, schema, seed)
Patein_Visit_Manager_Api.Data.DbInitializer.Initialize(app.Configuration);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
}

// JWT auth
app.UseAuthentication();
app.UseStaticFiles();
app.UseAuthorization();
app.MapControllers();
// Redirect root to login page
app.MapGet("/", async ctx => { ctx.Response.Redirect("/login.html"); await Task.CompletedTask; }).AllowAnonymous();
app.Run();
