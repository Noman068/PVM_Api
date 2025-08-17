// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
	public class PatientsController : ControllerBase
	{
		private readonly IPatientRepository _repository;
		private readonly IActivityLogService _activityLogService;

		public PatientsController(IPatientRepository repository, IActivityLogService activityLogService)
		{
			_repository = repository;
			_activityLogService = activityLogService;
		}

		[HttpGet]
		[Authorize(Policy = "Patients.Read")]
		public async Task<IActionResult> GetAll()
		{
			try
			{
				var patients = await _repository.GetAllAsync();
				await _activityLogService.LogActivityAsync("Get All Patients", true, $"Retrieved {patients.Count()} patients");
				return Ok(patients);
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Get All Patients", false, $"Error: {ex.Message}");
				throw;
			}
		}

		[HttpGet("names")]
		[Authorize]
		public async Task<IActionResult> GetNames()
		{
			try
			{
				var patients = await _repository.GetAllAsync();
				var names = patients
					.Select(p => ($"{p.FirstName} {p.LastName}").Trim())
					.Distinct()
					.OrderBy(n => n)
					.ToList();
				await _activityLogService.LogActivityAsync("Get Patient Names", true, $"Retrieved {names.Count} patient names");
				return Ok(names);
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Get Patient Names", false, $"Error: {ex.Message}");
				throw;
			}
		}

		[HttpGet("{id:int}")]
		public async Task<IActionResult> GetById(int id)
		{
			try
			{
				var patient = await _repository.GetByIdAsync(id);
				if (patient == null)
				{
					await _activityLogService.LogActivityAsync("Get Patient By ID", false, $"Patient ID {id} not found");
					return NotFound();
				}
				await _activityLogService.LogActivityAsync("Get Patient By ID", true, $"Retrieved patient ID: {id}, Name: {patient.FirstName} {patient.LastName}");
				return Ok(patient);
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Get Patient By ID", false, $"Error retrieving patient ID {id}: {ex.Message}");
				throw;
			}
		}

		[HttpPost]
		[Authorize(Policy = "Patients.Create")]
		public async Task<IActionResult> Create([FromBody] PatientCreateRequest request)
		{
			try
			{
				if (!ModelState.IsValid)
				{
					await _activityLogService.LogActivityAsync("Create Patient", false, "Invalid model state");
					return BadRequest(ModelState);
				}
				
				var patient = new Patient
				{
					FirstName = request.FirstName,
					LastName = request.LastName,
					Phone = request.Phone,
					Email = request.Email
				};
				// Get user information for history tracking
				var userName = User.Identity?.Name ?? "Unknown";
				var userRole = User.Claims.FirstOrDefault(c => c.Type == "role")?.Value ?? "User";
				
				var id = await _repository.CreateAsync(patient, userName, userRole);
				patient.Id = id;
				
				await _activityLogService.LogActivityAsync("Create Patient", true, $"Created patient ID: {id}, Name: {request.FirstName} {request.LastName}");
				
				return CreatedAtAction(nameof(GetById), new { id }, patient);
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Create Patient", false, $"Error: {ex.Message}");
				throw;
			}
		}

		[HttpPut("{id:int}")]
		[Authorize(Policy = "Patients.Update")]
		public async Task<IActionResult> Update(int id, [FromBody] PatientCreateRequest request)
		{
			try
			{
				var entity = await _repository.GetByIdAsync(id);
				if (entity == null)
				{
					await _activityLogService.LogActivityAsync("Update Patient", false, $"Patient ID {id} not found");
					return NotFound();
				}
				
				var oldName = $"{entity.FirstName} {entity.LastName}";
				entity.FirstName = request.FirstName;
				entity.LastName = request.LastName;
				entity.Phone = request.Phone;
				entity.Email = request.Email;
				
				// Get user information for history tracking
				var userName = User.Identity?.Name ?? "Unknown";
				var userRole = User.Claims.FirstOrDefault(c => c.Type == "role")?.Value ?? "User";
				
				var ok = await _repository.UpdateAsync(entity, userName, userRole);
				if (!ok)
				{
					await _activityLogService.LogActivityAsync("Update Patient", false, $"Failed to update patient ID: {id}");
					return StatusCode(500);
				}
				
				await _activityLogService.LogActivityAsync("Update Patient", true, $"Updated patient ID: {id}, Name: {oldName} -> {request.FirstName} {request.LastName}");
				return NoContent();
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Update Patient", false, $"Error updating patient ID {id}: {ex.Message}");
				throw;
			}
		}

		[HttpDelete("{id:int}")]
		[Authorize(Policy = "Patients.Delete")]
		public async Task<IActionResult> Delete(int id)
		{
			try
			{
				var patient = await _repository.GetByIdAsync(id);
				if (patient == null)
				{
					await _activityLogService.LogActivityAsync("Delete Patient", false, $"Patient ID {id} not found");
					return NotFound();
				}
				
				// Get user information for history tracking
				var userName = User.Identity?.Name ?? "Unknown";
				var userRole = User.Claims.FirstOrDefault(c => c.Type == "role")?.Value ?? "User";
				
				var ok = await _repository.DeleteAsync(id, userName, userRole);
				if (!ok)
				{
					await _activityLogService.LogActivityAsync("Delete Patient", false, $"Failed to delete patient ID: {id}");
					return NotFound();
				}
				
				await _activityLogService.LogActivityAsync("Delete Patient", true, $"Deleted patient ID: {id}, Name: {patient.FirstName} {patient.LastName}");
				return NoContent();
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Delete Patient", false, $"Error deleting patient ID {id}: {ex.Message}");
				throw;
			}
		}

		[HttpDelete("delete-by-name")]
		[Authorize(Roles = "Admin,Receptionist")]
		public async Task<IActionResult> DeleteByName([FromQuery] string patientFullName, [FromServices] Patein_Visit_Manager_Api.Data.ISqlConnectionFactory factory)
		{
			try
			{
				var parts = (patientFullName ?? "").Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
				if (parts.Length < 2)
				{
					await _activityLogService.LogActivityAsync("Delete Patient By Name", false, "Please provide full name as 'First Last'");
					return BadRequest("Please provide full name as 'First Last'");
				}
				
				using var conn = factory.CreateConnection();
				var db = (SqlConnection)conn;
				await db.OpenAsync();
				using var cmd = db.CreateCommand();
				cmd.CommandText = "Patient_DeleteCascadeByName";
				cmd.CommandType = CommandType.StoredProcedure;
				cmd.Parameters.Add(new SqlParameter("@FirstName", parts[0]));
				cmd.Parameters.Add(new SqlParameter("@LastName", parts[1]));
				
				// Use ExecuteScalarAsync to get the return value from the stored procedure
				var result = await cmd.ExecuteScalarAsync();
				var success = result != null && Convert.ToInt32(result) == 1;
				
				// Log the actual result for debugging
				await _activityLogService.LogActivityAsync("Delete Patient Debug", true, $"Stored procedure result: {result}, Success: {success}");
				
				if (success)
				{
					await _activityLogService.LogActivityAsync("Delete Patient By Name", true, $"Deleted patient: {patientFullName}");
					return Ok(new { message = "Patient deleted successfully", patientName = patientFullName });
				}
				else
				{
					await _activityLogService.LogActivityAsync("Delete Patient By Name", false, $"Patient not found: {patientFullName}");
					return NotFound(new { message = "Patient not found", patientName = patientFullName });
				}
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Delete Patient By Name", false, $"Error deleting patient {patientFullName}: {ex.Message}");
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
				cmd.CommandText = "SELECT TOP 1 PatientId FROM PatientHistory WHERE Undone = 0 ORDER BY Id DESC";
				cmd.CommandType = CommandType.Text;
				
				var result = await cmd.ExecuteScalarAsync();
				if (result == null)
				{
					await _activityLogService.LogActivityAsync("Undo Last Patient", false, "No patient action to undo");
					return NotFound("No patient action to undo");
				}
				
				var patientId = Convert.ToInt32(result);
				var ok = await _repository.UndoAsync(patientId);
				
				if (ok)
				{
					await _activityLogService.LogActivityAsync("Undo Last Patient", true, $"Undid last patient action ID: {patientId}");
					return Ok(new { message = "Last patient action undone successfully", patientId });
				}
				else
				{
					await _activityLogService.LogActivityAsync("Undo Last Patient", false, $"Failed to undo last patient action ID: {patientId}");
					return StatusCode(500, "Failed to undo last patient action");
				}
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Undo Last Patient", false, $"Error: {ex.Message}");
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
				cmd.CommandText = "SELECT TOP 1 PatientId FROM PatientHistory WHERE Undone = 1 ORDER BY Id DESC";
				cmd.CommandType = CommandType.Text;
				
				var result = await cmd.ExecuteScalarAsync();
				if (result == null)
				{
					await _activityLogService.LogActivityAsync("Redo Last Patient", false, "No patient action to redo");
					return NotFound("No patient action to redo");
				}
				
				var patientId = Convert.ToInt32(result);
				var ok = await _repository.RedoAsync(patientId);
				
				if (ok)
				{
					await _activityLogService.LogActivityAsync("Redo Last Patient", true, $"Redid last patient action ID: {patientId}");
					return Ok(new { message = "Last patient action redone successfully", patientId });
				}
				else
				{
					await _activityLogService.LogActivityAsync("Redo Last Patient", false, $"Failed to redo last patient action ID: {patientId}");
					return StatusCode(500, "Failed to redo last patient action");
				}
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Redo Last Patient", false, $"Error: {ex.Message}");
				throw;
			}
		}
	}
}
