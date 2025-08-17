// Author: Noman Nawaz Cheema
// Date: 2025-08-16

namespace Patein_Visit_Manager_Api.Models.DTOs
{
	public class DoctorCreateRequest
	{
		public string FirstName { get; set; }
		public string LastName { get; set; }
		public string Specialty { get; set; }
	}

	public class DoctorResponse
	{
		public int Id { get; set; }
		public string FirstName { get; set; }
		public string LastName { get; set; }
		public string Specialty { get; set; }
	}
}
