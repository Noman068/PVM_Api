// Author: Noman Nawaz Cheema
// Date: 2025-08-16

namespace Patein_Visit_Manager_Api.Models.DTOs
{
	public class RegisterRequest
	{
		public string Username { get; set; }
		public string Password { get; set; }
		public string Role { get; set; } // Admin or Receptionist
	}

	public class LoginRequest
	{
		public string Username { get; set; }
		public string Password { get; set; }
	}

	public class AuthResponse
	{
		public string Token { get; set; }
		public string Username { get; set; }
		public string Role { get; set; }
	}

	public class RoleCreateRequest
	{
		public string Role { get; set; }
		public string[] Permissions { get; set; }
	}

	public class DeleteRoleRequest
	{
		public string Username { get; set; }
		public string Password { get; set; }
		public string RoleName { get; set; }
	}
}
