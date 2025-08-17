// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using System;
using System.Data;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Patein_Visit_Manager_Api.Data;
using Patein_Visit_Manager_Api.Repositories.Interfaces;

namespace Patein_Visit_Manager_Api.Services
{
	public class ActivityLogService : IActivityLogService
	{
		private readonly ISqlConnectionFactory _factory;
		private readonly IHttpContextAccessor _httpContextAccessor;

		public ActivityLogService(ISqlConnectionFactory factory, IHttpContextAccessor httpContextAccessor)
		{
			_factory = factory;
			_httpContextAccessor = httpContextAccessor;
		}

		public async Task LogActivityAsync(string action, bool performed, string details = "", string role = "")
		{
			try
			{
				var userId = "";
				var userRole = role;

				// Try to get user info from current context
				if (_httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated == true)
				{
					userId = _httpContextAccessor.HttpContext.User.Identity.Name ?? "";
					
					// Get role from claims if not provided
					if (string.IsNullOrEmpty(role))
					{
						var roleClaim = _httpContextAccessor.HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.Role);
						userRole = roleClaim?.Value ?? "Unknown";
					}
				}

				await LogActivityAsync(action, performed, details, userRole, userId);
			}
			catch (Exception ex)
			{
				// Log error but don't throw to avoid breaking the main functionality
				Console.WriteLine($"Error logging activity: {ex.Message}");
			}
		}

		public async Task LogActivityAsync(string action, bool performed, string details, string role, string userId)
		{
			try
			{
				using var conn = _factory.CreateConnection();
				var db = (SqlConnection)conn;
				await db.OpenAsync();
				using var cmd = (SqlCommand)db.CreateCommand();
				cmd.CommandText = "INSERT INTO dbo.ActivityLogs (Action, Performed, Role, Timestamp, Details, UserId) VALUES (@Action, @Performed, @Role, @Timestamp, @Details, @UserId)";
				cmd.CommandType = CommandType.Text;
				cmd.Parameters.Add(new SqlParameter("@Action", action));
				cmd.Parameters.Add(new SqlParameter("@Performed", performed));
				cmd.Parameters.Add(new SqlParameter("@Role", role));
				cmd.Parameters.Add(new SqlParameter("@Timestamp", DateTime.UtcNow));
				cmd.Parameters.Add(new SqlParameter("@Details", details));
				cmd.Parameters.Add(new SqlParameter("@UserId", userId));
				await cmd.ExecuteNonQueryAsync();
			}
			catch (Exception ex)
			{
				// Log error but don't throw to avoid breaking the main functionality
				Console.WriteLine($"Error logging activity: {ex.Message}");
			}
		}
	}
}
