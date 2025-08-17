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
				// Get user information for history tracking
				var userName = User.Identity?.Name ?? "Unknown";
				var userRole = User.Claims.FirstOrDefault(c => c.Type == "role")?.Value ?? "User";
				
				var id = await _repo.CreateAsync(d, userName, userRole);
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
				
				// Get user information for history tracking
				var userName = User.Identity?.Name ?? "Unknown";
				var userRole = User.Claims.FirstOrDefault(c => c.Type == "role")?.Value ?? "User";
				
				var ok = await _repo.UpdateAsync(d, userName, userRole);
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
				
				// Get user information for history tracking
				var userName = User.Identity?.Name ?? "Unknown";
				var userRole = User.Claims.FirstOrDefault(c => c.Type == "role")?.Value ?? "User";
				
				var ok = await _repo.DeleteAsync(id, userName, userRole);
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
				
				// Use ExecuteScalarAsync to get the return value from the stored procedure
				var result = await cmd.ExecuteScalarAsync();
				var success = result != null && Convert.ToInt32(result) == 1;
				
				// Log the actual result for debugging
				await _activityLogService.LogActivityAsync("Delete Doctor Debug", true, $"Stored procedure result: {result}, Success: {success}");
				
				if (success)
				{
					await _activityLogService.LogActivityAsync("Delete Doctor By Name", true, $"Deleted doctor: {doctorFullName}");
					return Ok(new { message = "Doctor deleted successfully", doctorName = doctorFullName });
				}
				else
				{
					await _activityLogService.LogActivityAsync("Delete Doctor By Name", false, $"Doctor not found: {doctorFullName}");
					return NotFound(new { message = "Doctor not found", doctorName = doctorFullName });
				}
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Delete Doctor By Name", false, $"Error deleting doctor {doctorFullName}: {ex.Message}");
				throw;
			}
		}

		[HttpPost("undo-last")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> UndoLast([FromServices] Patein_Visit_Manager_Api.Data.ISqlConnectionFactory factory)
		{
			try
			{
				using var conn = factory.CreateConnection();
				var db = (SqlConnection)conn;
				await db.OpenAsync();
				using var cmd = db.CreateCommand();
				cmd.CommandText = "SELECT TOP 1 DoctorId FROM DoctorHistory WHERE Undone = 0 ORDER BY Id DESC";
				cmd.CommandType = CommandType.Text;
				
				var result = await cmd.ExecuteScalarAsync();
				if (result == null)
				{
					await _activityLogService.LogActivityAsync("Undo Last Doctor", false, "No doctor action to undo");
					return NotFound("No doctor action to undo");
				}
				
				var doctorId = Convert.ToInt32(result);
				var ok = await _repo.UndoAsync(doctorId);
				
				if (ok)
				{
					await _activityLogService.LogActivityAsync("Undo Last Doctor", true, $"Undid last doctor action ID: {doctorId}");
					return Ok(new { message = "Last doctor action undone successfully", doctorId });
				}
				else
				{
					await _activityLogService.LogActivityAsync("Undo Last Doctor", false, $"Failed to undo last doctor action ID: {doctorId}");
					return StatusCode(500, "Failed to undo last doctor action");
				}
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Undo Last Doctor", false, $"Error: {ex.Message}");
				throw;
			}
		}

		[HttpPost("redo-last")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> RedoLast([FromServices] Patein_Visit_Manager_Api.Data.ISqlConnectionFactory factory)
		{
			try
			{
				using var conn = factory.CreateConnection();
				var db = (SqlConnection)conn;
				await db.OpenAsync();
				using var cmd = db.CreateCommand();
				cmd.CommandText = "SELECT TOP 1 DoctorId FROM DoctorHistory WHERE Undone = 1 ORDER BY Id DESC";
				cmd.CommandType = CommandType.Text;
				
				var result = await cmd.ExecuteScalarAsync();
				if (result == null)
				{
					await _activityLogService.LogActivityAsync("Redo Last Doctor", false, "No doctor action to redo");
					return NotFound("No doctor action to redo");
				}
				
				var doctorId = Convert.ToInt32(result);
				var ok = await _repo.RedoAsync(doctorId);
				
				if (ok)
				{
					await _activityLogService.LogActivityAsync("Redo Last Doctor", true, $"Redid last doctor action ID: {doctorId}");
					return Ok(new { message = "Last doctor action redone successfully", doctorId });
				}
				else
				{
					await _activityLogService.LogActivityAsync("Redo Last Doctor", false, $"Failed to redo last doctor action ID: {doctorId}");
					return StatusCode(500, "Failed to redo last doctor action");
				}
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Redo Last Doctor", false, $"Error: {ex.Message}");
				throw;
			}
		}
	}
}
