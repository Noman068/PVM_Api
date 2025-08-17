// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using System.Collections.Generic;
using System.Threading.Tasks;
using Patein_Visit_Manager_Api.Models.Domain;

namespace Patein_Visit_Manager_Api.Repositories.Interfaces
{
	public interface IDoctorRepository
	{
		Task<IEnumerable<Doctor>> GetAllAsync();
		Task<Doctor> GetByIdAsync(int id);
		Task<int> CreateAsync(Doctor doctor);
		Task<bool> UpdateAsync(Doctor doctor);
		Task<bool> DeleteAsync(int id);
	}
}
