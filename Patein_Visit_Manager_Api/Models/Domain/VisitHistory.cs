// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using System;

namespace Patein_Visit_Manager_Api.Models.Domain
{
	public class VisitHistory
	{
		public int Id { get; set; }
		public int VisitId { get; set; }
		public string Action { get; set; } // Create, Update, Delete
		public string BeforeJson { get; set; }
		public string AfterJson { get; set; }
		public string PerformedBy { get; set; }
		public string Role { get; set; }
		public DateTime Timestamp { get; set; }
		public bool Undone { get; set; }
	}
}


