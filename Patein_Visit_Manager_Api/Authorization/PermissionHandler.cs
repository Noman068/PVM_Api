// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.SqlClient;
using Patein_Visit_Manager_Api.Data;

namespace Patein_Visit_Manager_Api.Authorization
{
	public sealed class PermissionHandler : AuthorizationHandler<PermissionRequirement>
	{
		private readonly ISqlConnectionFactory _factory;
		private readonly IHttpContextAccessor _httpContextAccessor;
		public PermissionHandler(ISqlConnectionFactory factory, IHttpContextAccessor accessor)
		{
			_factory = factory;
			_httpContextAccessor = accessor;
		}

		protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
		{
			var role = context.User.FindFirstValue(ClaimTypes.Role);
			if (string.IsNullOrEmpty(role)) return;
			
			// First check database for explicit permissions
			await using var conn = (SqlConnection)_factory.CreateConnection();
			await conn.OpenAsync();
			await using var cmd = conn.CreateCommand();
			cmd.CommandText = @"SELECT 1 FROM RolePermissions rp JOIN Roles r ON r.Id = rp.RoleId WHERE r.Name=@Role AND rp.Permission=@Perm";
			cmd.Parameters.Add(new SqlParameter("@Role", role));
			cmd.Parameters.Add(new SqlParameter("@Perm", requirement.Permission));
			var result = await cmd.ExecuteScalarAsync();
			if (result != null)
			{
				context.Succeed(requirement);
				return;
			}
			
			// Fallback defaults for built-in roles (same logic as GetMyPermissions)
			if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
			{
				// Admin has all permissions
				var allPermissions = new[] { 
					"Visits.Read", "Visits.Create", "Visits.Update", "Visits.Delete",
					"Patients.Read", "Patients.Create", "Patients.Update", "Patients.Delete",
					"Doctors.Read", "Doctors.Create", "Doctors.Update", "Doctors.Delete",
					"Fees.Read", "Activity.Read" 
				};
				if (allPermissions.Contains(requirement.Permission))
				{
					context.Succeed(requirement);
					return;
				}
			}
			else if (string.Equals(role, "Receptionist", StringComparison.OrdinalIgnoreCase))
			{
				// Receptionist has limited permissions
				var receptionistPermissions = new[] { 
					"Visits.Create", "Visits.Update", "Visits.Delete" 
				};
				if (receptionistPermissions.Contains(requirement.Permission))
				{
					context.Succeed(requirement);
					return;
				}
			}
		}
	}
}


