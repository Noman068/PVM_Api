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
using System.Linq;

namespace Patein_Visit_Manager_Api.Controllers
{
	[ApiController]
	[Route("api/[controller]")]
	public class VisitsController : ControllerBase
	{
		private readonly IVisitRepository _repo;
		private readonly IActivityLogService _activityLogService;

		public VisitsController(IVisitRepository repo, IActivityLogService activityLogService)
		{
			_repo = repo;
			_activityLogService = activityLogService;
		}

		[HttpGet]
		[Authorize(Policy = "Visits.Read")]
		public async Task<IActionResult> GetAll([FromQuery] string? patientName, [FromQuery] string? doctorName, [FromQuery] DateTime? date, [FromQuery] string? type)
		{
			try
			{
				IEnumerable<Visit> result;
			if (patientName != null || doctorName != null || date != null || type != null)
			{
					result = await _repo.SearchAsync(patientName, doctorName, date, type);
					await _activityLogService.LogActivityAsync("Search Visits", true, $"Searched with filters: Patient={patientName}, Doctor={doctorName}, Date={date}, Type={type}");
				}
				else
				{
					result = await _repo.GetAllAsync();
					await _activityLogService.LogActivityAsync("Get All Visits", true, "Retrieved all visits");
				}
				return Ok(result);
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Get Visits", false, $"Error: {ex.Message}");
				throw;
			}
		}

		[HttpGet("search-detailed")]
		[Authorize]
		public async Task<IActionResult> SearchDetailed([FromQuery] string? patientName, [FromQuery] string? doctorName, [FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo, [FromQuery] string? type)
		{
			try
			{
				var result = await _repo.SearchDetailedAsync(patientName, doctorName, dateFrom, dateTo, type);
				await _activityLogService.LogActivityAsync("Search Detailed Visits", true, $"Detailed search: Patient={patientName}, Doctor={doctorName}, DateFrom={dateFrom}, DateTo={dateTo}, Type={type}");
				return Ok(result);
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Search Detailed Visits", false, $"Error: {ex.Message}");
				throw;
			}
		}

		[HttpGet("{id:int}")]
		public async Task<IActionResult> GetById(int id)
		{
			try
		{
			var v = await _repo.GetByIdAsync(id);
				if (v == null)
				{
					await _activityLogService.LogActivityAsync("Get Visit By ID", false, $"Visit ID {id} not found");
					return NotFound();
				}
				await _activityLogService.LogActivityAsync("Get Visit By ID", true, $"Retrieved visit ID: {id}");
				return Ok(v);
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Get Visit By ID", false, $"Error retrieving visit ID {id}: {ex.Message}");
				throw;
			}
		}

		[HttpPost]
		[Authorize(Policy = "Visits.Create")]
		public async Task<IActionResult> Create([FromBody] VisitCreateRequest req)
		{
			try
			{
				// Validate Patient ID (positive integer)
				if (req.PatientId <= 0)
				{
					await _activityLogService.LogActivityAsync("Create Visit", false, "Invalid Patient ID: must be positive");
					return BadRequest("Patient ID must be a positive number");
				}
				
				// Validate Doctor ID (positive integer)
				if (req.DoctorId <= 0)
				{
					await _activityLogService.LogActivityAsync("Create Visit", false, "Invalid Doctor ID: must be positive");
					return BadRequest("Doctor ID must be a positive number");
				}
				
				// Validate visit date range (2010-2026)
				var visitYear = req.VisitDate.Year;
				if (visitYear < 2010 || visitYear > 2026)
				{
					await _activityLogService.LogActivityAsync("Create Visit", false, "Invalid visit date: must be between 2010-2026");
					return BadRequest("Visit date must be between 2010 and 2026");
				}
				
				// Validate Visit Type (not empty)
				if (string.IsNullOrWhiteSpace(req.VisitType))
				{
					await _activityLogService.LogActivityAsync("Create Visit", false, "Visit type is required");
					return BadRequest("Visit type is required");
				}
				
				// Validate Duration (1-480 minutes)
				if (req.DurationMinutes < 1 || req.DurationMinutes > 480)
				{
					await _activityLogService.LogActivityAsync("Create Visit", false, "Invalid duration: must be between 1-480 minutes");
					return BadRequest("Duration must be between 1 and 480 minutes");
				}
				
				// Check for conflicts within 30 minutes
				var conflicts = await _repo.GetConflictsAsync(req.PatientId, req.VisitDate);
				if (conflicts.Any())
				{
					await _activityLogService.LogActivityAsync("Create Visit", false, "Conflict detected: visit within 30 minutes exists");
					return BadRequest("Patient has existing visits within 30 minutes of this time. Please choose a different time.");
				}
				
			var v = new Visit { PatientId = req.PatientId, DoctorId = req.DoctorId, VisitDate = req.VisitDate, VisitType = req.VisitType, Notes = req.Notes, DurationMinutes = req.DurationMinutes };
			var id = await _repo.CreateAsync(v);
			v.Id = id;
				
				await _activityLogService.LogActivityAsync("Create Visit", true, $"Created visit ID: {id}, Patient: {req.PatientId}, Doctor: {req.DoctorId}, Type: {req.VisitType}");
				
			return CreatedAtAction(nameof(GetById), new { id }, v);
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Create Visit", false, $"Error: {ex.Message}");
				throw;
			}
		}

		[HttpPost("create-by-names")]
		[Authorize(Roles = "Admin,Receptionist")]
		public async Task<IActionResult> CreateByNames([FromBody] VisitCreateByNamesRequest req)
		{
			try
			{
				// Validate Patient Names (alphabets and spaces only)
				if (string.IsNullOrWhiteSpace(req.PatientFirstName) || string.IsNullOrWhiteSpace(req.PatientLastName))
				{
					await _activityLogService.LogActivityAsync("Create Visit By Names", false, "Both patient first name and last name are required");
					return BadRequest("Both patient first name and last name are required");
				}
				
				if (!System.Text.RegularExpressions.Regex.IsMatch(req.PatientFirstName, @"^[a-zA-Z\s]+$") || 
					!System.Text.RegularExpressions.Regex.IsMatch(req.PatientLastName, @"^[a-zA-Z\s]+$"))
				{
					await _activityLogService.LogActivityAsync("Create Visit By Names", false, "Patient names must contain only alphabets and spaces");
					return BadRequest("Patient names must contain only alphabets and spaces");
				}
				
				// Validate Doctor Names (alphabets and spaces only)
				if (string.IsNullOrWhiteSpace(req.DoctorFirstName) || string.IsNullOrWhiteSpace(req.DoctorLastName))
				{
					await _activityLogService.LogActivityAsync("Create Visit By Names", false, "Both doctor first name and last name are required");
					return BadRequest("Both doctor first name and last name are required");
				}
				
				if (!System.Text.RegularExpressions.Regex.IsMatch(req.DoctorFirstName, @"^[a-zA-Z\s]+$") || 
					!System.Text.RegularExpressions.Regex.IsMatch(req.DoctorLastName, @"^[a-zA-Z\s]+$"))
				{
					await _activityLogService.LogActivityAsync("Create Visit By Names", false, "Doctor names must contain only alphabets and spaces");
					return BadRequest("Doctor names must contain only alphabets and spaces");
				}
				
				// Validate visit date range (2010-2026)
				var visitYear = req.VisitDate.Year;
				if (visitYear < 2010 || visitYear > 2026)
				{
					await _activityLogService.LogActivityAsync("Create Visit By Names", false, "Invalid visit date: must be between 2010-2026");
					return BadRequest("Visit date must be between 2010 and 2026");
				}
				
				// Validate Visit Type (not empty)
				if (string.IsNullOrWhiteSpace(req.VisitType))
				{
					await _activityLogService.LogActivityAsync("Create Visit By Names", false, "Visit type is required");
					return BadRequest("Visit type is required");
				}
				
				// Validate Duration (1-480 minutes)
				if (req.DurationMinutes < 1 || req.DurationMinutes > 480)
				{
					await _activityLogService.LogActivityAsync("Create Visit By Names", false, "Invalid duration: must be between 1-480 minutes");
					return BadRequest("Duration must be between 1 and 480 minutes");
				}
				
				// Validate email format if provided
				if (!string.IsNullOrWhiteSpace(req.PatientEmail) && 
					!System.Text.RegularExpressions.Regex.IsMatch(req.PatientEmail, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
				{
					await _activityLogService.LogActivityAsync("Create Visit By Names", false, "Invalid email format");
					return BadRequest("Invalid email format");
				}
				
				var result = await _repo.CreateByNamesAsync(
					req.PatientFirstName,
					req.PatientLastName,
					req.PatientPhone ?? string.Empty,
					req.PatientEmail ?? string.Empty,
					req.DoctorFirstName,
					req.DoctorLastName,
					req.DoctorSpecialty ?? string.Empty,
					req.VisitDate,
					req.VisitType,
					req.Notes ?? string.Empty,
					req.DurationMinutes
				);
				
				await _activityLogService.LogActivityAsync("Create Visit By Names", true, $"Created visit ID: {result.visitId}, Patient: {req.PatientFirstName} {req.PatientLastName}, Doctor: {req.DoctorFirstName} {req.DoctorLastName}, Type: {req.VisitType}");
				
				return CreatedAtAction(nameof(GetById), new { id = result.visitId }, new { visitId = result.visitId, patientId = result.patientId, doctorId = result.doctorId });
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Create Visit By Names", false, $"Error: {ex.Message}");
				throw;
			}
		}

		[HttpPut("{id:int}")]
		[Authorize(Policy = "Visits.Update")]
		public async Task<IActionResult> Update(int id, [FromBody] VisitCreateRequest req)
		{
			try
		{
			var v = await _repo.GetByIdAsync(id);
				if (v == null)
				{
					await _activityLogService.LogActivityAsync("Update Visit", false, $"Visit ID {id} not found");
					return NotFound();
				}
				
				var oldVisit = new { v.PatientId, v.DoctorId, v.VisitDate, v.VisitType, v.Notes, v.DurationMinutes };
				
				v.PatientId = req.PatientId; 
				v.DoctorId = req.DoctorId; 
				v.VisitDate = req.VisitDate; 
				v.VisitType = req.VisitType; 
				v.Notes = req.Notes; 
				v.DurationMinutes = req.DurationMinutes;
				
			var ok = await _repo.UpdateAsync(v);
				if (ok)
				{
					await _activityLogService.LogActivityAsync("Update Visit", true, $"Updated visit ID: {id}, Patient: {req.PatientId}, Doctor: {req.DoctorId}, Type: {req.VisitType}");
					return NoContent();
				}
				else
				{
					await _activityLogService.LogActivityAsync("Update Visit", false, $"Failed to update visit ID: {id}");
					return StatusCode(500);
				}
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Update Visit", false, $"Error updating visit ID {id}: {ex.Message}");
				throw;
			}
		}

		[HttpPut("{id:int}/details")]
		[Authorize(Policy = "Visits.Update")]
		public async Task<IActionResult> UpdateDetails(int id, [FromBody] VisitUpdateDetailsRequest req)
		{
			try
			{
				var v = await _repo.GetByIdAsync(id);
				if (v == null)
				{
					await _activityLogService.LogActivityAsync("Update Visit Details", false, $"Visit ID {id} not found");
					return NotFound();
				}
				
				// Validate visit date range (2010-2026)
				var visitYear = req.VisitDate.Year;
				if (visitYear < 2010 || visitYear > 2026)
				{
					await _activityLogService.LogActivityAsync("Update Visit Details", false, "Invalid visit date: must be between 2010-2026");
					return BadRequest("Visit date must be between 2010 and 2026");
				}
				
				// Validate Visit Type (not empty)
				if (string.IsNullOrWhiteSpace(req.VisitType))
				{
					await _activityLogService.LogActivityAsync("Update Visit Details", false, "Visit type is required");
					return BadRequest("Visit type is required");
				}
				
				// Validate Duration (1-480 minutes)
				if (req.DurationMinutes < 1 || req.DurationMinutes > 480)
				{
					await _activityLogService.LogActivityAsync("Update Visit Details", false, "Invalid duration: must be between 1-480 minutes");
					return BadRequest("Duration must be between 1 and 480 minutes");
				}
				
				// Only update the visit details, keep patient and doctor IDs unchanged
				v.VisitDate = req.VisitDate;
				v.VisitType = req.VisitType;
				v.Notes = req.Notes;
				v.DurationMinutes = req.DurationMinutes;
				
				var ok = await _repo.UpdateAsync(v);
				if (ok)
				{
					await _activityLogService.LogActivityAsync("Update Visit Details", true, $"Updated visit details ID: {id}, Type: {req.VisitType}");
					return Ok(new { message = "Visit details updated successfully" });
				}
				else
				{
					await _activityLogService.LogActivityAsync("Update Visit Details", false, $"Failed to update visit details ID: {id}");
					return StatusCode(500, new { message = "Failed to update visit details" });
				}
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Update Visit Details", false, $"Error updating visit details ID {id}: {ex.Message}");
				throw;
			}
		}

		[HttpDelete("{id:int}")]
		[Authorize(Policy = "Visits.Delete")]
		public async Task<IActionResult> Delete(int id)
		{
			try
			{
				var visit = await _repo.GetByIdAsync(id);
				if (visit == null)
				{
					await _activityLogService.LogActivityAsync("Delete Visit", false, $"Visit ID {id} not found");
					return NotFound();
				}
				
			var ok = await _repo.DeleteAsync(id);
				if (ok)
				{
					await _activityLogService.LogActivityAsync("Delete Visit", true, $"Deleted visit ID: {id}, Patient: {visit.PatientId}, Doctor: {visit.DoctorId}, Type: {visit.VisitType}");
					return NoContent();
				}
				else
				{
					await _activityLogService.LogActivityAsync("Delete Visit", false, $"Failed to delete visit ID: {id}");
					return NotFound();
				}
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Delete Visit", false, $"Error deleting visit ID {id}: {ex.Message}");
				throw;
			}
		}

		[HttpGet("weekly-summary")]
		[Authorize(Policy = "Visits.Read")]
		public async Task<IActionResult> WeeklySummary()
		{
			try
			{
				var result = await _repo.GetWeeklySummaryAsync();
				await _activityLogService.LogActivityAsync("Get Weekly Summary", true, "Retrieved weekly visit summary");
				return Ok(result);
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Get Weekly Summary", false, $"Error: {ex.Message}");
				throw;
			}
		}

		[HttpGet("by-type-count")]
		[Authorize(Policy = "Visits.Read")]
		public async Task<IActionResult> ByTypeCount()
		{
			try
			{
				var result = await _repo.GetCountsByTypeAsync();
				await _activityLogService.LogActivityAsync("Get Visit Counts By Type", true, "Retrieved visit counts by type");
				return Ok(result);
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Get Visit Counts By Type", false, $"Error: {ex.Message}");
				throw;
			}
		}

		[HttpGet("by-patient/{name}")]
		[Authorize(Policy = "Visits.Read")]
		public async Task<IActionResult> ByPatient(string name)
		{
			try
			{
				var result = await _repo.GetByPatientNameAsync(name);
				await _activityLogService.LogActivityAsync("Get Visits By Patient", true, $"Retrieved visits for patient: {name}");
				return Ok(result);
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Get Visits By Patient", false, $"Error retrieving visits for patient {name}: {ex.Message}");
				throw;
			}
		}

		[HttpGet("check-conflicts")]
		[Authorize(Policy = "Visits.Read")]
		public async Task<IActionResult> CheckConflicts([FromQuery] int patientId, [FromQuery] DateTime visitDate)
		{
			try
			{
				// Check for visits within 30 minutes of the proposed visit date
				var conflicts = await _repo.GetConflictsAsync(patientId, visitDate);
				await _activityLogService.LogActivityAsync("Check Conflicts", true, $"Checked conflicts for patient ID: {patientId}, date: {visitDate}");
				return Ok(conflicts);
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Check Conflicts", false, $"Error checking conflicts: {ex.Message}");
				throw;
			}
		}

		[HttpPut("{id:int}/update-by-names")]
		[Authorize(Policy = "Visits.Update")]
		public async Task<IActionResult> UpdateByNames(int id, [FromBody] VisitUpdateByNamesRequest req)
		{
			try
			{
				var result = await _repo.UpdateByNamesAsync(
					id,
					req.PatientFirstName,
					req.PatientLastName,
					req.PatientPhone ?? string.Empty,
					req.PatientEmail ?? string.Empty,
					req.DoctorFirstName,
					req.DoctorLastName,
					req.DoctorSpecialty ?? string.Empty,
					req.VisitDate,
					req.VisitType,
					req.Notes ?? string.Empty,
					req.DurationMinutes
				);
				
				if (result.updated)
				{
					await _activityLogService.LogActivityAsync("Update Visit By Names", true, $"Updated visit ID: {id}, Patient: {req.PatientFirstName} {req.PatientLastName}, Doctor: {req.DoctorFirstName} {req.DoctorLastName}");
					return NoContent();
				}
				else
				{
					await _activityLogService.LogActivityAsync("Update Visit By Names", false, $"Failed to update visit ID: {id}");
					return NotFound();
				}
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Update Visit By Names", false, $"Error updating visit ID {id}: {ex.Message}");
				throw;
			}
		}

		[HttpPut("update-by-patient-name")]
		[Authorize(Roles = "Admin,Receptionist")]
		public async Task<IActionResult> UpdateByPatientName([FromBody] UpdateByPatientNameRequest req)
		{
			try
			{
				// Validate Patient Full Name (alphabets and spaces only)
				if (string.IsNullOrWhiteSpace(req.PatientFullName))
				{
					await _activityLogService.LogActivityAsync("Update Visit By Patient Name", false, "Patient full name is required");
					return BadRequest("Patient full name is required");
				}
				
				if (!System.Text.RegularExpressions.Regex.IsMatch(req.PatientFullName, @"^[a-zA-Z\s]+$"))
				{
					await _activityLogService.LogActivityAsync("Update Visit By Patient Name", false, "Patient name must contain only alphabets and spaces");
					return BadRequest("Patient name must contain only alphabets and spaces");
				}
				
				var parts = (req.PatientFullName ?? "").Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
				if (parts.Length < 2) 
				{
					await _activityLogService.LogActivityAsync("Update Visit By Patient Name", false, "Please provide full name as 'First Last'");
					return BadRequest("Please provide full name as 'First Last'");
				}
				
				// Validate visit date range (2010-2026)
				var visitYear = req.VisitDate.Year;
				if (visitYear < 2010 || visitYear > 2026)
				{
					await _activityLogService.LogActivityAsync("Update Visit By Patient Name", false, "Invalid visit date: must be between 2010-2026");
					return BadRequest("Visit date must be between 2010 and 2026");
				}
				
				// Validate Visit Type (not empty)
				if (string.IsNullOrWhiteSpace(req.VisitType))
				{
					await _activityLogService.LogActivityAsync("Update Visit By Patient Name", false, "Visit type is required");
					return BadRequest("Visit type is required");
				}
				
				// Validate Duration (1-480 minutes)
				if (req.DurationMinutes < 1 || req.DurationMinutes > 480)
				{
					await _activityLogService.LogActivityAsync("Update Visit By Patient Name", false, "Invalid duration: must be between 1-480 minutes");
					return BadRequest("Duration must be between 1 and 480 minutes");
				}
				
				var patientName = string.Join(' ', parts[0], parts[1]);
				var results = await _repo.SearchDetailedAsync(patientName, null, req.VisitDate.Date, req.VisitDate.Date, null);
				var first = results.FirstOrDefault();
				if (first == null) 
				{
					await _activityLogService.LogActivityAsync("Update Visit By Patient Name", false, $"No visit found for patient: {req.PatientFullName}");
					return NotFound();
				}
				
				var id = first.Id;
				var names = first.DoctorName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
				var body = new VisitUpdateByNamesRequest
				{
					PatientFirstName = parts[0],
					PatientLastName = parts[1],
					DoctorFirstName = names.Length > 0 ? names[0] : string.Empty,
					DoctorLastName = names.Length > 1 ? names[1] : string.Empty,
					VisitDate = req.VisitDate,
					VisitType = req.VisitType,
					DurationMinutes = req.DurationMinutes,
					Notes = req.Notes
				};
				var result = await _repo.UpdateByNamesAsync(id, body.PatientFirstName, body.PatientLastName, string.Empty, string.Empty, body.DoctorFirstName, body.DoctorLastName, string.Empty, body.VisitDate, body.VisitType, body.Notes ?? string.Empty, body.DurationMinutes);
				
				if (result.updated)
				{
					await _activityLogService.LogActivityAsync("Update Visit By Patient Name", true, $"Updated visit for patient: {req.PatientFullName}, Type: {req.VisitType}");
					return NoContent();
				}
				else
				{
					await _activityLogService.LogActivityAsync("Update Visit By Patient Name", false, $"Failed to update visit for patient: {req.PatientFullName}");
					return NotFound();
				}
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Update Visit By Patient Name", false, $"Error updating visit for patient {req.PatientFullName}: {ex.Message}");
				throw;
			}
		}

		[HttpDelete("delete-by-patient-name")]
		[Authorize(Roles = "Admin,Receptionist")]
		public async Task<IActionResult> DeleteByPatientName([FromQuery] string patientFullName, [FromQuery] DateTime visitDate)
		{
			try
			{
				var parts = (patientFullName ?? "").Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
				if (parts.Length < 2) 
				{
					await _activityLogService.LogActivityAsync("Delete Visit By Patient Name", false, "Please provide full name as 'First Last'");
					return BadRequest("Please provide full name as 'First Last'");
				}
				
				var patientName = string.Join(' ', parts[0], parts[1]);
				var results = await _repo.SearchDetailedAsync(patientName, null, visitDate.Date, visitDate.Date, null);
				var first = results.FirstOrDefault();
				if (first == null) 
				{
					await _activityLogService.LogActivityAsync("Delete Visit By Patient Name", false, $"No visit found for patient: {patientFullName}");
					return NotFound();
				}
				
				var ok = await _repo.DeleteAsync(first.Id);
				if (ok)
				{
					await _activityLogService.LogActivityAsync("Delete Visit By Patient Name", true, $"Deleted visit for patient: {patientFullName}, Date: {visitDate}");
					return NoContent();
				}
				else
				{
					await _activityLogService.LogActivityAsync("Delete Visit By Patient Name", false, $"Failed to delete visit for patient: {patientFullName}");
					return NotFound();
				}
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Delete Visit By Patient Name", false, $"Error deleting visit for patient {patientFullName}: {ex.Message}");
				throw;
			}
		}

		[HttpPost("{id:int}/undo")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> Undo(int id)
		{
			try
			{
				var ok = await _repo.UndoAsync(id);
				if (ok)
				{
					await _activityLogService.LogActivityAsync("Undo Visit", true, $"Undid visit ID: {id}");
					return NoContent();
				}
				else
				{
					await _activityLogService.LogActivityAsync("Undo Visit", false, $"Failed to undo visit ID: {id}");
					return NotFound();
				}
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Undo Visit", false, $"Error undoing visit ID {id}: {ex.Message}");
				throw;
			}
		}

		[HttpPost("{id:int}/redo")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> Redo(int id)
		{
			try
			{
				var ok = await _repo.RedoAsync(id);
				if (ok)
				{
					await _activityLogService.LogActivityAsync("Redo Visit", true, $"Redid visit ID: {id}");
					return NoContent();
				}
				else
				{
					await _activityLogService.LogActivityAsync("Redo Visit", false, $"Failed to redo visit ID: {id}");
					return NotFound();
				}
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Redo Visit", false, $"Error redoing visit ID {id}: {ex.Message}");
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
				int? visitId = null;
				using (var cmd = db.CreateCommand())
				{
					cmd.CommandText = "SELECT TOP 1 VisitId FROM VisitHistory WHERE Undone = 0 ORDER BY Id DESC";
					cmd.CommandType = CommandType.Text;
					var result = await cmd.ExecuteScalarAsync();
					if (result != null && result != DBNull.Value) visitId = Convert.ToInt32(result);
				}
				if (visitId == null) 
				{
					await _activityLogService.LogActivityAsync("Undo Last Visit", false, "No visit to undo");
					return NotFound();
				}
				
				var ok = await _repo.UndoAsync(visitId.Value);
				if (ok)
				{
					await _activityLogService.LogActivityAsync("Undo Last Visit", true, $"Undid last visit ID: {visitId.Value}");
					return NoContent();
				}
				else
				{
					await _activityLogService.LogActivityAsync("Undo Last Visit", false, $"Failed to undo last visit ID: {visitId.Value}");
					return NotFound();
				}
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Undo Last Visit", false, $"Error: {ex.Message}");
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
				int? visitId = null;
				using (var cmd = db.CreateCommand())
				{
					cmd.CommandText = "SELECT TOP 1 VisitId FROM VisitHistory WHERE Undone = 1 ORDER BY Id DESC";
					cmd.CommandType = CommandType.Text;
					var result = await cmd.ExecuteScalarAsync();
					if (result != null && result != DBNull.Value) visitId = Convert.ToInt32(result);
				}
				if (visitId == null) 
				{
					await _activityLogService.LogActivityAsync("Redo Last Visit", false, "No visit to redo");
					return NotFound();
				}
				
				var ok = await _repo.RedoAsync(visitId.Value);
				if (ok)
				{
					await _activityLogService.LogActivityAsync("Redo Last Visit", true, $"Redid last visit ID: {visitId.Value}");
					return NoContent();
				}
				else
				{
					await _activityLogService.LogActivityAsync("Redo Last Visit", false, $"Failed to redo last visit ID: {visitId.Value}");
					return NotFound();
				}
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Redo Last Visit", false, $"Error: {ex.Message}");
				throw;
			}
		}

		[HttpPost("calculate-fee")]
		[Authorize(Roles = "Admin,Receptionist")]
		public async Task<IActionResult> CalculateFee([FromQuery] string patientFullName)
		{
			try
			{
				// Log the fee calculation activity
				await _activityLogService.LogActivityAsync("Fee Calculation", true, $"Calculated fee for patient: {patientFullName}");
				
				return Ok(new { message = "Fee calculation logged successfully" });
			}
			catch (Exception ex)
			{
				await _activityLogService.LogActivityAsync("Fee Calculation", false, $"Error calculating fee for patient {patientFullName}: {ex.Message}");
				throw;
			}
		}
	}
}
