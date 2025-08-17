// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Patein_Visit_Manager_Api.Repositories.Interfaces;
using Patein_Visit_Manager_Api.Services;

namespace Patein_Visit_Manager_Api.Controllers
{
	[ApiController]
	[Route("api/[controller]")]
	public class ActivityController : ControllerBase
	{
		private readonly IActivityRepository _repo;
		private readonly IActivityLogService _activityLogService;

		public ActivityController(IActivityRepository repo, IActivityLogService activityLogService)
		{
			_repo = repo;
			_activityLogService = activityLogService;
		}

		[HttpGet]
		[Authorize(Policy = "Activity.Read")]
		public async Task<IActionResult> GetAll()
		{
			try
			{
				var activities = await _repo.GetAllAsync();
				await _activityLogService.LogActivityAsync("Get Activity Logs", true, $"Retrieved {activities.Count()} activity logs");
				return Ok(activities);
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Get Activity Logs", false, $"Error: {ex.Message}");
				return StatusCode(500, new { error = ex.Message });
			}
		}
	}
}
