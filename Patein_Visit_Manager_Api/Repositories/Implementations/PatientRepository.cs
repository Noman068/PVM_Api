// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading.Tasks;
using Patein_Visit_Manager_Api.Data;
using Patein_Visit_Manager_Api.Models.Domain;

namespace Patein_Visit_Manager_Api.Repositories.Implementations
{
	public class PatientRepository : Patein_Visit_Manager_Api.Repositories.Interfaces.IPatientRepository
	{
		private readonly ISqlConnectionFactory _connectionFactory;

		public PatientRepository(ISqlConnectionFactory connectionFactory)
		{
			_connectionFactory = connectionFactory;
		}

		public async Task<IEnumerable<Patient>> GetAllAsync()
		{
			var patients = new List<Patient>();
			using (var conn = _connectionFactory.CreateConnection())
			{
				var db = (DbConnection)conn;
				await db.OpenAsync();
				using var cmd = db.CreateCommand();
				cmd.CommandText = "Patient_GetAll";
				cmd.CommandType = CommandType.StoredProcedure;
				using var reader = await cmd.ExecuteReaderAsync();
				while (await reader.ReadAsync())
				{
					patients.Add(new Patient
					{
						Id = reader.GetInt32(0),
						FirstName = reader.GetString(1),
						LastName = reader.GetString(2),
						Phone = reader.IsDBNull(3) ? null : reader.GetString(3),
						Email = reader.IsDBNull(4) ? null : reader.GetString(4)
					});
				}
			}
			return patients;
		}

		public async Task<Patient> GetByIdAsync(int id)
		{
			using var conn = _connectionFactory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Patient_GetById";
			cmd.CommandType = CommandType.StoredProcedure;
			var p = cmd.CreateParameter(); p.ParameterName = "@Id"; p.Value = id; cmd.Parameters.Add(p);
			using var reader = await cmd.ExecuteReaderAsync();
			if (await reader.ReadAsync())
			{
				return new Patient
				{
					Id = reader.GetInt32(0),
					FirstName = reader.GetString(1),
					LastName = reader.GetString(2),
					Phone = reader.IsDBNull(3) ? null : reader.GetString(3),
					Email = reader.IsDBNull(4) ? null : reader.GetString(4)
				};
			}
			return null;
		}

		public async Task<int> CreateAsync(Patient patient, string performedBy = null, string role = null)
		{
			using var conn = _connectionFactory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Patient_Create";
			cmd.CommandType = CommandType.StoredProcedure;
			AddParam(cmd, "@FirstName", patient.FirstName);
			AddParam(cmd, "@LastName", patient.LastName);
			AddParam(cmd, "@Phone", (object?)patient.Phone ?? DBNull.Value);
			AddParam(cmd, "@Email", (object?)patient.Email ?? DBNull.Value);
			AddParam(cmd, "@PerformedBy", (object?)performedBy ?? DBNull.Value);
			AddParam(cmd, "@Role", (object?)role ?? DBNull.Value);
			var result = await cmd.ExecuteScalarAsync();
			return (result is int id) ? id : System.Convert.ToInt32(result);
		}

		public async Task<bool> UpdateAsync(Patient patient, string performedBy = null, string role = null)
		{
			using var conn = _connectionFactory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Patient_Update";
			cmd.CommandType = CommandType.StoredProcedure;
			AddParam(cmd, "@Id", patient.Id);
			AddParam(cmd, "@FirstName", patient.FirstName);
			AddParam(cmd, "@LastName", patient.LastName);
			AddParam(cmd, "@Phone", (object?)patient.Phone ?? DBNull.Value);
			AddParam(cmd, "@Email", (object?)patient.Email ?? DBNull.Value);
			AddParam(cmd, "@PerformedBy", (object?)performedBy ?? DBNull.Value);
			AddParam(cmd, "@Role", (object?)role ?? DBNull.Value);
			var rows = await cmd.ExecuteScalarAsync();
			return System.Convert.ToInt32(rows) > 0;
		}

		public async Task<bool> DeleteAsync(int id, string performedBy = null, string role = null)
		{
			using var conn = _connectionFactory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Patient_Delete";
			cmd.CommandType = CommandType.StoredProcedure;
			AddParam(cmd, "@Id", id);
			AddParam(cmd, "@PerformedBy", (object?)performedBy ?? DBNull.Value);
			AddParam(cmd, "@Role", (object?)role ?? DBNull.Value);
			var rows = await cmd.ExecuteScalarAsync();
			return System.Convert.ToInt32(rows) > 0;
		}

		public async Task<bool> UndoAsync(int id)
		{
			using var conn = _connectionFactory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Patient_Undo";
			cmd.CommandType = CommandType.StoredProcedure;
			AddParam(cmd, "@PatientId", id);
			var result = await cmd.ExecuteScalarAsync();
			return result != null && Convert.ToInt32(result) == 1;
		}

		public async Task<bool> RedoAsync(int id)
		{
			using var conn = _connectionFactory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Patient_Redo";
			cmd.CommandType = CommandType.StoredProcedure;
			AddParam(cmd, "@PatientId", id);
			var result = await cmd.ExecuteScalarAsync();
			return result != null && Convert.ToInt32(result) == 1;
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
