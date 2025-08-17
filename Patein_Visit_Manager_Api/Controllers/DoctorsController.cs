// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Patein_Visit_Manager_Api.Models.Domain;
using Patein_Visit_Manager_Api.Models.DTOs;
using Patein_Visit_Manager_Api.Repositories.Interfaces;
using Patein_Visit_Manager_Api.Services;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Patein_Visit_Manager_Api.Controllers
{
	[ApiController]
	[Route("api/[controller]")]
	public class DoctorsController : ControllerBase
	{
		private readonly IDoctorRepository _repo;
		private readonly IActivityLogService _activityLogService;

		public DoctorsController(IDoctorRepository repo, IActivityLogService activityLogService)
		{
			_repo = repo;
			_activityLogService = activityLogService;
		}

		[HttpGet]
		[Authorize(Policy = "Doctors.Read")]
		public async Task<IActionResult> GetAll()
		{
			try
			{
				var doctors = await _repo.GetAllAsync();
				await _activityLogService.LogActivityAsync("Get All Doctors", true, $"Retrieved {doctors.Count()} doctors");
				return Ok(doctors);
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Get All Doctors", false, $"Error: {ex.Message}");
				throw;
			}
		}

		[HttpGet("names")]
		[Authorize]
		public async Task<IActionResult> GetNames()
		{
			try
			{
				var docs = await _repo.GetAllAsync();
				var names = docs
					.Select(d => ($"{d.FirstName} {d.LastName}").Trim())
					.Distinct()
					.OrderBy(n => n)
					.ToList();
				await _activityLogService.LogActivityAsync("Get Doctor Names", true, $"Retrieved {names.Count} doctor names");
				return Ok(names);
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Get Doctor Names", false, $"Error: {ex.Message}");
				throw;
			}
		}

		[HttpGet("search")]
		[Authorize]
		public async Task<IActionResult> Search([FromQuery] string? firstName, [FromQuery] string? lastName)
		{
			try
			{
				var docs = await _repo.GetAllAsync();
				var filtered = docs.AsQueryable();
				
				if (!string.IsNullOrWhiteSpace(firstName))
				{
					filtered = filtered.Where(d => d.FirstName.Contains(firstName, StringComparison.OrdinalIgnoreCase));
				}
				
				if (!string.IsNullOrWhiteSpace(lastName))
				{
					filtered = filtered.Where(d => d.LastName.Contains(lastName, StringComparison.OrdinalIgnoreCase));
				}
				
				var result = filtered.ToList();
				await _activityLogService.LogActivityAsync("Search Doctors", true, $"Searched doctors: FirstName={firstName}, LastName={lastName}, Found={result.Count}");
				return Ok(result);
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Search Doctors", false, $"Error: {ex.Message}");
				throw;
			}
		}

		[HttpGet("{id:int}")]
		public async Task<IActionResult> GetById(int id)
		{
			try
			{
				var d = await _repo.GetByIdAsync(id);
				if (d == null)
				{
					await _activityLogService.LogActivityAsync("Get Doctor By ID", false, $"Doctor ID {id} not found");
					return NotFound();
				}
				await _activityLogService.LogActivityAsync("Get Doctor By ID", true, $"Retrieved doctor ID: {id}, Name: {d.FirstName} {d.LastName}");
				return Ok(d);
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Get Doctor By ID", false, $"Error retrieving doctor ID {id}: {ex.Message}");
				throw;
			}
		}

		[HttpPost]
		[Authorize(Policy = "Doctors.Create")]
		public async Task<IActionResult> Create([FromBody] DoctorCreateRequest req)
		{
			try
			{
				var d = new Doctor { FirstName = req.FirstName, LastName = req.LastName, Specialty = req.Specialty };
				var id = await _repo.CreateAsync(d);
				d.Id = id;
				
				await _activityLogService.LogActivityAsync("Create Doctor", true, $"Created doctor ID: {id}, Name: {req.FirstName} {req.LastName}, Specialty: {req.Specialty}");
				
				return CreatedAtAction(nameof(GetById), new { id }, d);
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Create Doctor", false, $"Error: {ex.Message}");
				throw;
			}
		}

		[HttpPut("{id:int}")]
		[Authorize(Policy = "Doctors.Update")]
		public async Task<IActionResult> Update(int id, [FromBody] DoctorCreateRequest req)
		{
			try
			{
				var d = await _repo.GetByIdAsync(id);
				if (d == null)
				{
					await _activityLogService.LogActivityAsync("Update Doctor", false, $"Doctor ID {id} not found");
					return NotFound();
				}
				
				var oldName = $"{d.FirstName} {d.LastName}";
				d.FirstName = req.FirstName; 
				d.LastName = req.LastName; 
				d.Specialty = req.Specialty;
				
				var ok = await _repo.UpdateAsync(d);
				if (!ok)
				{
					await _activityLogService.LogActivityAsync("Update Doctor", false, $"Failed to update doctor ID: {id}");
					return StatusCode(500);
				}
				
				await _activityLogService.LogActivityAsync("Update Doctor", true, $"Updated doctor ID: {id}, Name: {oldName} -> {req.FirstName} {req.LastName}, Specialty: {req.Specialty}");
				return NoContent();
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Update Doctor", false, $"Error updating doctor ID {id}: {ex.Message}");
				throw;
			}
		}

		[HttpDelete("{id:int}")]
		[Authorize(Policy = "Doctors.Delete")]
		public async Task<IActionResult> Delete(int id)
		{
			try
			{
				var doctor = await _repo.GetByIdAsync(id);
				if (doctor == null)
				{
					await _activityLogService.LogActivityAsync("Delete Doctor", false, $"Doctor ID {id} not found");
					return NotFound();
				}
				
				var ok = await _repo.DeleteAsync(id);
				if (!ok)
				{
					await _activityLogService.LogActivityAsync("Delete Doctor", false, $"Failed to delete doctor ID: {id}");
					return NotFound();
				}
				
				await _activityLogService.LogActivityAsync("Delete Doctor", true, $"Deleted doctor ID: {id}, Name: {doctor.FirstName} {doctor.LastName}");
				return NoContent();
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Delete Doctor", false, $"Error deleting doctor ID {id}: {ex.Message}");
				throw;
			}
		}

		[HttpDelete("delete-by-name")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> DeleteByName([FromQuery] string doctorFullName, [FromServices] Patein_Visit_Manager_Api.Data.ISqlConnectionFactory factory)
		{
			try
			{
				var parts = (doctorFullName ?? "").Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
				if (parts.Length < 2)
				{
					await _activityLogService.LogActivityAsync("Delete Doctor By Name", false, "Please provide full name as 'First Last'");
					return BadRequest("Please provide full name as 'First Last'");
				}
				
				using var conn = factory.CreateConnection();
				var db = (SqlConnection)conn;
				await db.OpenAsync();
				using var cmd = db.CreateCommand();
				cmd.CommandText = "Doctor_DeleteCascadeByName";
				cmd.CommandType = CommandType.StoredProcedure;
				cmd.Parameters.Add(new SqlParameter("@FirstName", parts[0]));
				cmd.Parameters.Add(new SqlParameter("@LastName", parts[1]));
				var result = await cmd.ExecuteNonQueryAsync();
				
				if (result > 0)
				{
					await _activityLogService.LogActivityAsync("Delete Doctor By Name", true, $"Deleted doctor: {doctorFullName}");
					return NoContent();
				}
				else
				{
					await _activityLogService.LogActivityAsync("Delete Doctor By Name", false, $"Doctor not found: {doctorFullName}");
					return NotFound();
				}
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Delete Doctor By Name", false, $"Error deleting doctor {doctorFullName}: {ex.Message}");
				throw;
			}
		}
	}
}
