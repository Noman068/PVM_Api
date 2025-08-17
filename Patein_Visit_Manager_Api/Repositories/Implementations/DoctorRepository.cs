// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading.Tasks;
using Patein_Visit_Manager_Api.Data;
using Patein_Visit_Manager_Api.Models.Domain;
using Patein_Visit_Manager_Api.Repositories.Interfaces;

namespace Patein_Visit_Manager_Api.Repositories.Implementations
{
	public class DoctorRepository : IDoctorRepository
	{
		private readonly ISqlConnectionFactory _factory;
		public DoctorRepository(ISqlConnectionFactory factory) { _factory = factory; }

		public async Task<IEnumerable<Doctor>> GetAllAsync()
		{
			var list = new List<Doctor>();
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Doctor_GetAll";
			cmd.CommandType = CommandType.StoredProcedure;
			using var reader = await cmd.ExecuteReaderAsync();
			while (await reader.ReadAsync())
			{
				list.Add(new Doctor
				{
					Id = reader.GetInt32(0),
					FirstName = reader.GetString(1),
					LastName = reader.GetString(2),
					Specialty = reader.IsDBNull(3) ? null : reader.GetString(3)
				});
			}
			return list;
		}

		public async Task<Doctor> GetByIdAsync(int id)
		{
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Doctor_GetById";
			cmd.CommandType = CommandType.StoredProcedure;
			Add(cmd, "@Id", id);
			using var reader = await cmd.ExecuteReaderAsync();
			if (await reader.ReadAsync())
			{
				return new Doctor
				{
					Id = reader.GetInt32(0),
					FirstName = reader.GetString(1),
					LastName = reader.GetString(2),
					Specialty = reader.IsDBNull(3) ? null : reader.GetString(3)
				};
			}
			return null;
		}

		public async Task<int> CreateAsync(Doctor doctor)
		{
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Doctor_Create";
			cmd.CommandType = CommandType.StoredProcedure;
			Add(cmd, "@FirstName", doctor.FirstName);
			Add(cmd, "@LastName", doctor.LastName);
			Add(cmd, "@Specialty", (object?)doctor.Specialty ?? DBNull.Value);
			var result = await cmd.ExecuteScalarAsync();
			return (result is int id) ? id : System.Convert.ToInt32(result);
		}

		public async Task<bool> UpdateAsync(Doctor doctor)
		{
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Doctor_Update";
			cmd.CommandType = CommandType.StoredProcedure;
			Add(cmd, "@Id", doctor.Id);
			Add(cmd, "@FirstName", doctor.FirstName);
			Add(cmd, "@LastName", doctor.LastName);
			Add(cmd, "@Specialty", (object?)doctor.Specialty ?? DBNull.Value);
			var rows = await cmd.ExecuteScalarAsync();
			return System.Convert.ToInt32(rows) > 0;
		}

		public async Task<bool> DeleteAsync(int id)
		{
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Doctor_Delete";
			cmd.CommandType = CommandType.StoredProcedure;
			Add(cmd, "@Id", id);
			var rows = await cmd.ExecuteScalarAsync();
			return System.Convert.ToInt32(rows) > 0;
		}

		private static void Add(IDbCommand cmd, string name, object value)
		{
			var p = cmd.CreateParameter(); p.ParameterName = name; p.Value = value; cmd.Parameters.Add(p);
		}
	}
}
