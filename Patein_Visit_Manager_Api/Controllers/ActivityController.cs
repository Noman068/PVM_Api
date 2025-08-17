// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Patein_Visit_Manager_Api.Repositories.Interfaces;

namespace Patein_Visit_Manager_Api.Controllers
{
	[ApiController]
	[Route("api/[controller]")]
	public class ActivityController : ControllerBase
	{
		private readonly IActivityRepository _repo;
		public ActivityController(IActivityRepository repo) { _repo = repo; }

		[HttpGet]
		[Authorize(Policy = "Activity.Read")]
		public async Task<IActionResult> GetAll() => Ok(await _repo.GetAllAsync());
	}
}
