// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using System.Threading.Tasks;

namespace Patein_Visit_Manager_Api.Services
{
	public interface IActivityLogService
	{
		Task LogActivityAsync(string action, bool performed, string details = "", string role = "");
		Task LogActivityAsync(string action, bool performed, string details, string role, string userId);
	}
}
