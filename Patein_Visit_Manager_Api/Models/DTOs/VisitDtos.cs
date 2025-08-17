// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using System;

namespace Patein_Visit_Manager_Api.Models.DTOs
{
	public class VisitCreateRequest
	{
		public int PatientId { get; set; }
		public int DoctorId { get; set; }
		public DateTime VisitDate { get; set; }
		public string VisitType { get; set; }
		public string Notes { get; set; }
		public int DurationMinutes { get; set; }
	}

	public class VisitTypeCount
	{
		public string VisitType { get; set; }
		public int Count { get; set; }
	}

	public class VisitCreateByNamesRequest
	{
		public string PatientFirstName { get; set; }
		public string PatientLastName { get; set; }
		public string? PatientPhone { get; set; }
		public string? PatientEmail { get; set; }

		public string DoctorFirstName { get; set; }
		public string DoctorLastName { get; set; }
		public string? DoctorSpecialty { get; set; }

		public DateTime VisitDate { get; set; }
		public string VisitType { get; set; }
		public string? Notes { get; set; }
		public int DurationMinutes { get; set; }
	}

	public class VisitUpdateByNamesRequest
	{
		public string PatientFirstName { get; set; }
		public string PatientLastName { get; set; }
		public string? PatientPhone { get; set; }
		public string? PatientEmail { get; set; }

		public string DoctorFirstName { get; set; }
		public string DoctorLastName { get; set; }
		public string? DoctorSpecialty { get; set; }

		public DateTime VisitDate { get; set; }
		public string VisitType { get; set; }
		public string? Notes { get; set; }
		public int DurationMinutes { get; set; }
	}

	public class VisitSearchResult
	{
		public int Id { get; set; }
		public string PatientName { get; set; }
		public string DoctorName { get; set; }
		public DateTime VisitDate { get; set; }
		public string VisitType { get; set; }
		public int DurationMinutes { get; set; }
		public int BaseFee { get; set; }
		public int TotalFee { get; set; }
		public int Fee { get; set; }
	}

	public class UpdateByPatientNameRequest
	{
		public string PatientFullName { get; set; }
		public DateTime VisitDate { get; set; }
		public string VisitType { get; set; }
		public int DurationMinutes { get; set; }
		public string? Notes { get; set; }
	}

	public class VisitUpdateDetailsRequest
	{
		public DateTime VisitDate { get; set; }
		public string VisitType { get; set; }
		public int DurationMinutes { get; set; }
		public string? Notes { get; set; }
	}
}
