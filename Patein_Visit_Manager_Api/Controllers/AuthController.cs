// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Patein_Visit_Manager_Api.Models.DTOs;
using Patein_Visit_Manager_Api.Services;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Security.Claims;

namespace Patein_Visit_Manager_Api.Controllers
{
	[ApiController]
	[Route("api/[controller]")]
	public class AuthController : ControllerBase
	{
		private readonly IAuthService _authService;
		private readonly IActivityLogService _activityLogService;

		public AuthController(IAuthService authService, IActivityLogService activityLogService)
		{
			_authService = authService;
			_activityLogService = activityLogService;
		}

		[HttpPost("register")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> Register([FromBody] RegisterRequest req)
		{
			try
			{
				var id = await _authService.RegisterAsync(req.Username, req.Password, req.Role);
				await _activityLogService.LogActivityAsync("Register User", true, $"Registered user: {req.Username}, Role: {req.Role}", "Admin");
				return Ok(new { id });
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Register User", false, $"Error registering user {req.Username}: {ex.Message}", "Admin");
				throw;
			}
		}

		[HttpPost("login")]
		[AllowAnonymous]
		public async Task<IActionResult> Login([FromBody] LoginRequest req)
		{
			try
			{
				var result = await _authService.LoginAsync(req.Username, req.Password);
				if (result.token == null)
				{
					await _activityLogService.LogActivityAsync("Login", false, $"Failed login attempt for user: {req.Username}", "Anonymous");
					return Unauthorized();
				}
				
				await _activityLogService.LogActivityAsync("Login", true, $"Successful login for user: {req.Username}, Role: {result.role}", result.role);
				return Ok(new AuthResponse { Token = result.token, Username = req.Username, Role = result.role });
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Login", false, $"Error during login for user {req.Username}: {ex.Message}", "Anonymous");
				throw;
			}
		}

		[HttpPost("roles")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> CreateRole([FromBody] RoleCreateRequest req, [FromServices] Patein_Visit_Manager_Api.Data.ISqlConnectionFactory factory)
		{
			try
			{
				if (string.IsNullOrWhiteSpace(req.Role) || req.Permissions == null)
				{
					await _activityLogService.LogActivityAsync("Create Role", false, "Invalid role or permissions data", "Admin");
					return BadRequest();
				}
				
				using var conn = factory.CreateConnection();
				var db = (SqlConnection)conn;
				await db.OpenAsync();
				using var tx = await db.BeginTransactionAsync();
				try
				{
					// Insert role
					int roleId;
					using (var cmd = db.CreateCommand())
					{
						cmd.Transaction = (SqlTransaction)tx;
						cmd.CommandText = "IF NOT EXISTS (SELECT 1 FROM Roles WHERE Name=@Name) BEGIN INSERT INTO Roles(Name) VALUES(@Name); SELECT SCOPE_IDENTITY(); END ELSE SELECT -1";
						cmd.CommandType = CommandType.Text;
						cmd.Parameters.Add(new SqlParameter("@Name", req.Role.Trim()));
						var result = await cmd.ExecuteScalarAsync();
						roleId = Convert.ToInt32(result);
					}
					if (roleId == -1) 
					{ 
						await tx.RollbackAsync(); 
						await _activityLogService.LogActivityAsync("Create Role", false, $"Role already exists: {req.Role}", "Admin");
						return Conflict("Role exists"); 
					}
					
					// Insert permissions
					foreach (var p in req.Permissions)
					{
						using var pc = db.CreateCommand();
						pc.Transaction = (SqlTransaction)tx;
						pc.CommandText = "INSERT INTO RolePermissions(RoleId, Permission) VALUES(@RoleId, @Permission)";
						pc.CommandType = CommandType.Text;
						pc.Parameters.Add(new SqlParameter("@RoleId", roleId));
						pc.Parameters.Add(new SqlParameter("@Permission", p));
						await pc.ExecuteNonQueryAsync();
					}
					await tx.CommitAsync();
					
					await _activityLogService.LogActivityAsync("Create Role", true, $"Created role: {req.Role} with {req.Permissions.Count()} permissions", "Admin");
					return Ok(new { roleId });
				}
				catch
				{
					await tx.RollbackAsync();
					await _activityLogService.LogActivityAsync("Create Role", false, $"Error creating role: {req.Role}", "Admin");
					throw;
				}
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Create Role", false, $"Error: {ex.Message}", "Admin");
				throw;
			}
		}

		[HttpGet("permissions")]
		[Authorize]
		public async Task<IActionResult> GetMyPermissions([FromServices] Patein_Visit_Manager_Api.Data.ISqlConnectionFactory factory)
		{
			try
			{
				var role = User.FindFirstValue(ClaimTypes.Role);
				if (string.IsNullOrWhiteSpace(role)) 
				{
					await _activityLogService.LogActivityAsync("Get Permissions", false, "No role found for user", "Unknown");
					return Ok(Array.Empty<string>());
				}
				
				var fromDb = new List<string>();
				using (var conn = (SqlConnection)factory.CreateConnection())
				{
					await conn.OpenAsync();
					using var cmd = conn.CreateCommand();
					cmd.CommandText = @"SELECT rp.Permission FROM RolePermissions rp JOIN Roles r ON r.Id = rp.RoleId WHERE r.Name=@n";
					cmd.Parameters.Add(new SqlParameter("@n", role));
					using var r = await cmd.ExecuteReaderAsync();
					while (await r.ReadAsync()) fromDb.Add(r.GetString(0));
				}
				
				// If no permissions found in database, provide fallback permissions for built-in roles
				if (fromDb.Count == 0)
				{
					// Fallback defaults for built-in roles
					var all = new[] { "Visits.Read","Visits.Create","Visits.Update","Visits.Delete","Patients.Read","Patients.Create","Patients.Update","Patients.Delete","Doctors.Read","Doctors.Create","Doctors.Update","Doctors.Delete","Fees.Read","Activity.Read" };
					if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase)) 
					{
						fromDb.AddRange(all);
					}
					else if (string.Equals(role, "Receptionist", StringComparison.OrdinalIgnoreCase)) 
					{
						fromDb.AddRange(new[] { "Visits.Create","Visits.Update","Visits.Delete" });
					}
				}
				
				await _activityLogService.LogActivityAsync("Get Permissions", true, $"Retrieved {fromDb.Count} permissions for role: {role}", role);
				return Ok(fromDb);
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Get Permissions", false, $"Error: {ex.Message}", "Unknown");
				throw;
			}
		}

		[HttpDelete("delete-role")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> DeleteRole([FromBody] DeleteRoleRequest req, [FromServices] Patein_Visit_Manager_Api.Data.ISqlConnectionFactory factory)
		{
			if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password) || string.IsNullOrWhiteSpace(req.RoleName))
			{
				return BadRequest("Username, password, and role name are required");
			}

			// Prevent deletion of Admin role
			if (string.Equals(req.RoleName, "Admin", StringComparison.OrdinalIgnoreCase))
			{
				return BadRequest("Cannot delete Admin role. This is a protected role.");
			}

			using var conn = factory.CreateConnection();
			var db = (SqlConnection)conn;
			await db.OpenAsync();
			using var tx = await db.BeginTransactionAsync();
			try
			{
				// First, verify the user credentials and get their role
				string actualRole = null;
				using (var cmd = db.CreateCommand())
				{
					cmd.Transaction = (SqlTransaction)tx;
					cmd.CommandText = @"SELECT Role FROM Users WHERE Username = @Username";
					cmd.CommandType = CommandType.Text;
					cmd.Parameters.Add(new SqlParameter("@Username", req.Username));
					var result = await cmd.ExecuteScalarAsync();
					if (result != null)
					{
						actualRole = result.ToString();
					}
				}

				if (actualRole == null)
				{
					await tx.RollbackAsync();
					return BadRequest("User not found");
				}

				// Verify the role matches what was provided
				if (!string.Equals(actualRole, req.RoleName, StringComparison.OrdinalIgnoreCase))
				{
					await tx.RollbackAsync();
					return BadRequest("Role name does not match the user's actual role");
				}

				// Verify password (using BCrypt verification like the AuthService)
				using (var cmd = db.CreateCommand())
				{
					cmd.Transaction = (SqlTransaction)tx;
					cmd.CommandText = @"SELECT PasswordHash FROM Users WHERE Username = @Username";
					cmd.CommandType = CommandType.Text;
					cmd.Parameters.Add(new SqlParameter("@Username", req.Username));
					var passwordHash = await cmd.ExecuteScalarAsync();
					if (passwordHash == null)
					{
						await tx.RollbackAsync();
						return BadRequest("User not found");
					}
					
					// Verify password using BCrypt
					if (!BCrypt.Net.BCrypt.Verify(req.Password, passwordHash.ToString()))
					{
						await tx.RollbackAsync();
						return BadRequest("Invalid password");
					}
				}

				// Delete all users with this role
				using (var cmd = db.CreateCommand())
				{
					cmd.Transaction = (SqlTransaction)tx;
					cmd.CommandText = @"DELETE FROM Users WHERE Role = @RoleName";
					cmd.CommandType = CommandType.Text;
					cmd.Parameters.Add(new SqlParameter("@RoleName", req.RoleName));
					await cmd.ExecuteNonQueryAsync();
				}

				// Delete role permissions for this role
				using (var cmd = db.CreateCommand())
				{
					cmd.Transaction = (SqlTransaction)tx;
					cmd.CommandText = @"DELETE FROM RolePermissions WHERE RoleId IN (SELECT Id FROM Roles WHERE Name = @RoleName)";
					cmd.CommandType = CommandType.Text;
					cmd.Parameters.Add(new SqlParameter("@RoleName", req.RoleName));
					await cmd.ExecuteNonQueryAsync();
				}

				// Delete the role
				using (var cmd = db.CreateCommand())
				{
					cmd.Transaction = (SqlTransaction)tx;
					cmd.CommandText = @"DELETE FROM Roles WHERE Name = @RoleName";
					cmd.CommandType = CommandType.Text;
					cmd.Parameters.Add(new SqlParameter("@RoleName", req.RoleName));
					var rowsAffected = await cmd.ExecuteNonQueryAsync();
					if (rowsAffected == 0)
					{
						await tx.RollbackAsync();
						return BadRequest("Role not found");
					}
				}

				await tx.CommitAsync();
				return Ok(new { message = $"Role '{req.RoleName}' and all associated users have been deleted successfully" });
			}
			catch (Exception ex)
			{
				await tx.RollbackAsync();
				return StatusCode(500, $"Error deleting role: {ex.Message}");
			}
		}
	}
}
