// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using System.Collections.Generic;
using System.Threading.Tasks;
using Patein_Visit_Manager_Api.Models.Domain;

namespace Patein_Visit_Manager_Api.Repositories.Interfaces
{
	public interface IPatientRepository
	{
		Task<IEnumerable<Patient>> GetAllAsync();
		Task<Patient> GetByIdAsync(int id);
		Task<int> CreateAsync(Patient patient, string performedBy = null, string role = null);
		Task<bool> UpdateAsync(Patient patient, string performedBy = null, string role = null);
		Task<bool> DeleteAsync(int id, string performedBy = null, string role = null);
		Task<bool> UndoAsync(int id);
		Task<bool> RedoAsync(int id);
	}
}
