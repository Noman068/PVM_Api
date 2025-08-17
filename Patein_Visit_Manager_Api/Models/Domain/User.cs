// Author: Noman Nawaz Cheema
// Date: 2025-08-16

namespace Patein_Visit_Manager_Api.Models.Domain
{
	public class User
	{
		public int Id { get; set; }
		public string Username { get; set; }
		public string PasswordHash { get; set; }
		public string Role { get; set; } // Admin, Receptionist
	}
}
