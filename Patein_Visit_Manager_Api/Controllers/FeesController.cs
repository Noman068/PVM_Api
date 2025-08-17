// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Patein_Visit_Manager_Api.Repositories.Interfaces;

namespace Patein_Visit_Manager_Api.Controllers
{
	[ApiController]
	[Route("api/[controller]")]
	public class FeesController : ControllerBase
	{
		private readonly IFeeRepository _repo;
		public FeesController(IFeeRepository repo) { _repo = repo; }

		[HttpGet]
		[Authorize(Policy = "Fees.Read")]
		public async Task<IActionResult> GetAll() => Ok(await _repo.GetAllAsync());

		[HttpGet("{visitType}")]
		[Authorize(Policy = "Fees.Read")]
		public async Task<IActionResult> GetByType(string visitType)
		{
			var fee = await _repo.GetByTypeAsync(visitType);
			return fee == null ? NotFound() : Ok(fee);
		}
	}
}
