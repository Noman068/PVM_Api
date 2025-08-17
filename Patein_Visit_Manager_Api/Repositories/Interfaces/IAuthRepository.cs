// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using System.Threading.Tasks;
using Patein_Visit_Manager_Api.Models.Domain;

namespace Patein_Visit_Manager_Api.Repositories.Interfaces
{
	public interface IAuthRepository
	{
		Task<int> RegisterAsync(User user);
		Task<User> GetByUsernameAsync(string username);
	}
}
