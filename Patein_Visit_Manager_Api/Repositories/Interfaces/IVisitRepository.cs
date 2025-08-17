// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Patein_Visit_Manager_Api.Models.Domain;
using Patein_Visit_Manager_Api.Models.DTOs;

namespace Patein_Visit_Manager_Api.Repositories.Interfaces
{
	public interface IVisitRepository
	{
		Task<IEnumerable<Visit>> GetAllAsync();
		Task<Visit> GetByIdAsync(int id);
		Task<int> CreateAsync(Visit visit);
		Task<bool> UpdateAsync(Visit visit);
		Task<bool> DeleteAsync(int id);
		Task<IEnumerable<Visit>> SearchAsync(string patientName, string doctorName, DateTime? date, string type);
		Task<IEnumerable<VisitSearchResult>> SearchDetailedAsync(string patientName, string doctorName, DateTime? dateFrom, DateTime? dateTo, string type);
		Task<IEnumerable<Visit>> GetWeeklySummaryAsync();
		Task<IEnumerable<VisitTypeCount>> GetCountsByTypeAsync();
		Task<IEnumerable<Visit>> GetByPatientNameAsync(string patientName);
		Task<IEnumerable<Visit>> GetConflictsAsync(int patientId, DateTime visitDate);
		Task<(int visitId, int patientId, int doctorId)> CreateByNamesAsync(
			string patientFirstName,
			string patientLastName,
			string patientPhone,
			string patientEmail,
			string doctorFirstName,
			string doctorLastName,
			string doctorSpecialty,
			DateTime visitDate,
			string visitType,
			string notes,
			int durationMinutes);

		Task<(bool updated, int patientId, int doctorId)> UpdateByNamesAsync(
			int visitId,
			string patientFirstName,
			string patientLastName,
			string patientPhone,
			string patientEmail,
			string doctorFirstName,
			string doctorLastName,
			string doctorSpecialty,
			DateTime visitDate,
			string visitType,
			string notes,
			int durationMinutes);

		Task<bool> UndoAsync(int visitId);
		Task<bool> RedoAsync(int visitId);
	}
}
