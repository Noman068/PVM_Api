// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using System;

namespace Patein_Visit_Manager_Api.Models.Domain
{
	public class Visit
	{
		public int Id { get; set; }
		public int PatientId { get; set; }
		public int DoctorId { get; set; }
		public DateTime VisitDate { get; set; }
		public string VisitType { get; set; }
		public string Notes { get; set; }
		public int DurationMinutes { get; set; }
		public int Fee { get; set; }
	}
}
