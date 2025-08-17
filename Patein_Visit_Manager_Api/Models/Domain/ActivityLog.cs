// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using System;

namespace Patein_Visit_Manager_Api.Models.Domain
{
	public class ActivityLog
	{
		public int Id { get; set; }
		public string Action { get; set; }
		public bool Performed { get; set; }
		public string Role { get; set; }
		public DateTime Timestamp { get; set; }
		public string Details { get; set; }
		public string UserId { get; set; }
	}
}
