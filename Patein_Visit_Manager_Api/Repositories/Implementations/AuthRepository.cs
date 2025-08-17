// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using System.Data;
using System.Data.Common;
using System.Threading.Tasks;
using Patein_Visit_Manager_Api.Data;
using Patein_Visit_Manager_Api.Models.Domain;
using Patein_Visit_Manager_Api.Repositories.Interfaces;

namespace Patein_Visit_Manager_Api.Repositories.Implementations
{
	public class AuthRepository : IAuthRepository
	{
		private readonly ISqlConnectionFactory _connectionFactory;

		public AuthRepository(ISqlConnectionFactory connectionFactory)
		{
			_connectionFactory = connectionFactory;
		}

		public async Task<int> RegisterAsync(User user)
		{
			using var conn = _connectionFactory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "User_Create";
			cmd.CommandType = CommandType.StoredProcedure;
			AddParam(cmd, "@Username", user.Username);
			AddParam(cmd, "@PasswordHash", user.PasswordHash);
			AddParam(cmd, "@Role", user.Role);
			var result = await cmd.ExecuteScalarAsync();
			return (result is int id) ? id : System.Convert.ToInt32(result);
		}

		public async Task<User> GetByUsernameAsync(string username)
		{
			using var conn = _connectionFactory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "User_GetByUsername";
			cmd.CommandType = CommandType.StoredProcedure;
			AddParam(cmd, "@Username", username);
			using var reader = await cmd.ExecuteReaderAsync();
			if (await reader.ReadAsync())
			{
				return new User
				{
					Id = reader.GetInt32(0),
					Username = reader.GetString(1),
					PasswordHash = reader.GetString(2),
					Role = reader.GetString(3)
				};
			}
			return null;
		}

		private static void AddParam(IDbCommand cmd, string name, object value)
		{
			var p = cmd.CreateParameter();
			p.ParameterName = name;
			p.Value = value;
			cmd.Parameters.Add(p);
		}
	}
}
