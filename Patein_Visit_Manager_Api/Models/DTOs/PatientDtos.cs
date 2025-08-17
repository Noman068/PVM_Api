// Author: Noman Nawaz Cheema
// Date: 2025-08-16

namespace Patein_Visit_Manager_Api.Models.DTOs
{
	public class PatientCreateRequest
	{
		public string FirstName { get; set; }
		public string LastName { get; set; }
		public string Phone { get; set; }
		public string Email { get; set; }
	}

	public class PatientResponse
	{
		public int Id { get; set; }
		public string FirstName { get; set; }
		public string LastName { get; set; }
		public string Phone { get; set; }
		public string Email { get; set; }
	}
}
