// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading.Tasks;
using System.Text.Json;
using Patein_Visit_Manager_Api.Data;
using Patein_Visit_Manager_Api.Models.Domain;
using Patein_Visit_Manager_Api.Models.DTOs;
using Patein_Visit_Manager_Api.Repositories.Interfaces;

namespace Patein_Visit_Manager_Api.Repositories.Implementations
{
	public class VisitRepository : IVisitRepository
	{
		private readonly ISqlConnectionFactory _factory;
		public VisitRepository(ISqlConnectionFactory factory) { _factory = factory; }

		public async Task<IEnumerable<Visit>> GetAllAsync()
		{
			var list = new List<Visit>();
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Visit_GetAll";
			cmd.CommandType = CommandType.StoredProcedure;
			using var reader = await cmd.ExecuteReaderAsync();
			while (await reader.ReadAsync()) list.Add(Map(reader));
			return list;
		}

		public async Task<Visit> GetByIdAsync(int id)
		{
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Visit_GetById";
			cmd.CommandType = CommandType.StoredProcedure;
			Add(cmd, "@Id", id);
			using var reader = await cmd.ExecuteReaderAsync();
			if (await reader.ReadAsync()) return Map(reader);
			return null;
		}

		public async Task<int> CreateAsync(Visit visit)
		{
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var tx = await db.BeginTransactionAsync();
			try
			{
				// compute fee from Fees table: price * duration
				int baseFee = 0;
				using (var feeCmd = db.CreateCommand())
				{
					feeCmd.Transaction = (DbTransaction)tx;
					feeCmd.CommandText = "Fee_GetByType";
					feeCmd.CommandType = CommandType.StoredProcedure;
					Add(feeCmd, "@VisitType", visit.VisitType);
					using var fr = await feeCmd.ExecuteReaderAsync();
					if (await fr.ReadAsync()) baseFee = fr.GetInt32(2);
				}
				visit.Fee = baseFee * visit.DurationMinutes;

				int newId;
				using (var cmd = db.CreateCommand())
				{
					cmd.Transaction = (DbTransaction)tx;
					cmd.CommandText = "Visit_Create";
					cmd.CommandType = CommandType.StoredProcedure;
					Add(cmd, "@PatientId", visit.PatientId);
					Add(cmd, "@DoctorId", visit.DoctorId);
					Add(cmd, "@VisitDate", visit.VisitDate);
					Add(cmd, "@VisitType", visit.VisitType);
					Add(cmd, "@Notes", (object?)visit.Notes ?? DBNull.Value);
					Add(cmd, "@DurationMinutes", visit.DurationMinutes);
					Add(cmd, "@Fee", visit.Fee);
					var result = await cmd.ExecuteScalarAsync();
					newId = (result is int id) ? id : System.Convert.ToInt32(result);
				}

				// history with patient/doctor snapshot
				var afterState = await BuildStateAsync(db, (DbTransaction)tx, new Visit { Id = newId, PatientId = visit.PatientId, DoctorId = visit.DoctorId, VisitDate = visit.VisitDate, VisitType = visit.VisitType, Notes = visit.Notes, DurationMinutes = visit.DurationMinutes });
				using (var h = db.CreateCommand())
				{
					h.Transaction = (DbTransaction)tx;
					h.CommandText = "VisitHistory_Add";
					h.CommandType = CommandType.StoredProcedure;
					Add(h, "@VisitId", newId);
					Add(h, "@Action", "Create");
					Add(h, "@BeforeJson", DBNull.Value);
					Add(h, "@AfterJson", JsonSerializer.Serialize(afterState));
					Add(h, "@PerformedBy", "system");
					Add(h, "@Role", "system");
				}
				await tx.CommitAsync();
				return newId;
			}
			catch
			{
				await tx.RollbackAsync();
				throw;
			}
		}

		public async Task<bool> UpdateAsync(Visit visit)
		{
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var tx = await db.BeginTransactionAsync();
			try
			{
				Visit before;
				using (var g = db.CreateCommand())
				{
					g.Transaction = (DbTransaction)tx;
					g.CommandText = "Visit_GetById";
					g.CommandType = CommandType.StoredProcedure;
					Add(g, "@Id", visit.Id);
					using var r = await g.ExecuteReaderAsync();
					if (!await r.ReadAsync()) return false;
					before = Map(r);
				}

				int rows;
				using (var cmd = db.CreateCommand())
				{
					cmd.Transaction = (DbTransaction)tx;
					cmd.CommandText = "Visit_Update";
					cmd.CommandType = CommandType.StoredProcedure;
					Add(cmd, "@Id", visit.Id);
					Add(cmd, "@PatientId", visit.PatientId);
					Add(cmd, "@DoctorId", visit.DoctorId);
					Add(cmd, "@VisitDate", visit.VisitDate);
					Add(cmd, "@VisitType", visit.VisitType);
					Add(cmd, "@Notes", (object?)visit.Notes ?? DBNull.Value);
					Add(cmd, "@DurationMinutes", visit.DurationMinutes);
					rows = System.Convert.ToInt32(await cmd.ExecuteScalarAsync());
				}

				var afterState = await BuildStateAsync(db, (DbTransaction)tx, visit);
				var beforeState = await BuildStateAsync(db, (DbTransaction)tx, before);
				using (var h = db.CreateCommand())
				{
					h.Transaction = (DbTransaction)tx;
					h.CommandText = "VisitHistory_Add";
					h.CommandType = CommandType.StoredProcedure;
					Add(h, "@VisitId", visit.Id);
					Add(h, "@Action", "Update");
					Add(h, "@BeforeJson", JsonSerializer.Serialize(beforeState));
					Add(h, "@AfterJson", JsonSerializer.Serialize(afterState));
					Add(h, "@PerformedBy", "system");
					Add(h, "@Role", "system");
				}

				await tx.CommitAsync();
				return rows > 0;
			}
			catch
			{
				await tx.RollbackAsync();
				throw;
			}
		}

		public async Task<bool> DeleteAsync(int id)
		{
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var tx = await db.BeginTransactionAsync();
			try
			{
				Visit before;
				using (var g = db.CreateCommand())
				{
					g.Transaction = (DbTransaction)tx;
					g.CommandText = "Visit_GetById";
					g.CommandType = CommandType.StoredProcedure;
					Add(g, "@Id", id);
					using var r = await g.ExecuteReaderAsync();
					if (!await r.ReadAsync()) return false;
					before = Map(r);
				}

				int rows;
				using (var cmd = db.CreateCommand())
				{
					cmd.Transaction = (DbTransaction)tx;
					cmd.CommandText = "Visit_Delete";
					cmd.CommandType = CommandType.StoredProcedure;
					Add(cmd, "@Id", id);
					rows = System.Convert.ToInt32(await cmd.ExecuteScalarAsync());
				}

				var beforeState = await BuildStateAsync(db, (DbTransaction)tx, before);
				using (var h = db.CreateCommand())
				{
					h.Transaction = (DbTransaction)tx;
					h.CommandText = "VisitHistory_Add";
					h.CommandType = CommandType.StoredProcedure;
					Add(h, "@VisitId", id);
					Add(h, "@Action", "Delete");
					Add(h, "@BeforeJson", JsonSerializer.Serialize(beforeState));
					Add(h, "@AfterJson", DBNull.Value);
					Add(h, "@PerformedBy", "system");
					Add(h, "@Role", "system");
				}

				await tx.CommitAsync();
				return rows > 0;
			}
			catch
			{
				await tx.RollbackAsync();
				throw;
			}
		}

		public async Task<bool> UndoAsync(int visitId)
		{
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Visit_Undo";
			cmd.CommandType = CommandType.StoredProcedure;
			Add(cmd, "@VisitId", visitId);
			var rows = await cmd.ExecuteScalarAsync();
			return System.Convert.ToInt32(rows) > 0;
		}

		public async Task<bool> RedoAsync(int visitId)
		{
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Visit_Redo";
			cmd.CommandType = CommandType.StoredProcedure;
			Add(cmd, "@VisitId", visitId);
			var rows = await cmd.ExecuteScalarAsync();
			return System.Convert.ToInt32(rows) > 0;
		}

		public async Task<IEnumerable<Visit>> SearchAsync(string patientName, string doctorName, DateTime? date, string type)
		{
			var list = new List<Visit>();
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Visit_Search";
			cmd.CommandType = CommandType.StoredProcedure;
			Add(cmd, "@PatientName", (object?)patientName ?? DBNull.Value);
			Add(cmd, "@DoctorName", (object?)doctorName ?? DBNull.Value);
			if (date.HasValue)
			{
				Add(cmd, "@DateFrom", date.Value.Date);
				Add(cmd, "@DateTo", date.Value.Date);
			}
			else
			{
				Add(cmd, "@DateFrom", DBNull.Value);
				Add(cmd, "@DateTo", DBNull.Value);
			}
			Add(cmd, "@Type", (object?)type ?? DBNull.Value);
			using var reader = await cmd.ExecuteReaderAsync();
			while (await reader.ReadAsync()) list.Add(Map(reader));
			return list;
		}

		public async Task<IEnumerable<VisitSearchResult>> SearchDetailedAsync(string patientName, string doctorName, DateTime? dateFrom, DateTime? dateTo, string type)
		{
			var list = new List<VisitSearchResult>();
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Visit_SearchDetailed";
			cmd.CommandType = CommandType.StoredProcedure;
			Add(cmd, "@PatientName", (object?)patientName ?? DBNull.Value);
			Add(cmd, "@DoctorName", (object?)doctorName ?? DBNull.Value);
			Add(cmd, "@DateFrom", (object?)dateFrom ?? DBNull.Value);
			Add(cmd, "@DateTo", (object?)dateTo ?? DBNull.Value);
			Add(cmd, "@Type", (object?)type ?? DBNull.Value);
			using var reader = await cmd.ExecuteReaderAsync();
			while (await reader.ReadAsync())
			{
				list.Add(new VisitSearchResult
				{
					Id = reader.GetInt32(0),
					PatientName = reader.GetString(1),
					DoctorName = reader.GetString(2),
					VisitDate = reader.GetDateTime(3),
					VisitType = reader.GetString(4),
					DurationMinutes = reader.GetInt32(5),
					BaseFee = reader.IsDBNull(6) ? 0 : reader.GetInt32(6),
					TotalFee = reader.IsDBNull(7) ? 0 : reader.GetInt32(7)
				});
			}
			return list;
		}

		public async Task<IEnumerable<Visit>> GetWeeklySummaryAsync()
		{
			var list = new List<Visit>();
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Visit_WeeklySummary";
			cmd.CommandType = CommandType.StoredProcedure;
			using var reader = await cmd.ExecuteReaderAsync();
			while (await reader.ReadAsync()) list.Add(Map(reader));
			return list;
		}

		public async Task<IEnumerable<VisitTypeCount>> GetCountsByTypeAsync()
		{
			var list = new List<VisitTypeCount>();
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Visit_CountsByType";
			cmd.CommandType = CommandType.StoredProcedure;
			using var reader = await cmd.ExecuteReaderAsync();
			while (await reader.ReadAsync())
			{
				list.Add(new VisitTypeCount { VisitType = reader.GetString(0), Count = reader.GetInt32(1) });
			}
			return list;
		}

		public async Task<IEnumerable<Visit>> GetByPatientNameAsync(string patientName)
		{
			var list = new List<Visit>();
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Visit_ByPatientName";
			cmd.CommandType = CommandType.StoredProcedure;
			Add(cmd, "@PatientName", patientName);
			using var reader = await cmd.ExecuteReaderAsync();
			while (await reader.ReadAsync()) list.Add(Map(reader));
			return list;
		}

		public async Task<(int visitId, int patientId, int doctorId)> CreateByNamesAsync(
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
			int durationMinutes)
		{
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var tx = await db.BeginTransactionAsync();
			try
			{
				// Ensure or create patient
				int patientId;
				using (var cmd = db.CreateCommand())
				{
					cmd.Transaction = (DbTransaction)tx;
					cmd.CommandText = "Patient_EnsureByName";
					cmd.CommandType = CommandType.StoredProcedure;
					Add(cmd, "@FirstName", patientFirstName);
					Add(cmd, "@LastName", patientLastName);
					Add(cmd, "@Phone", (object?)patientPhone ?? DBNull.Value);
					Add(cmd, "@Email", (object?)patientEmail ?? DBNull.Value);
					var result = await cmd.ExecuteScalarAsync();
					patientId = (result is int idp) ? idp : System.Convert.ToInt32(result);
				}

				// Ensure or create doctor
				int doctorId;
				using (var cmd = db.CreateCommand())
				{
					cmd.Transaction = (DbTransaction)tx;
					cmd.CommandText = "Doctor_EnsureByName";
					cmd.CommandType = CommandType.StoredProcedure;
					Add(cmd, "@FirstName", doctorFirstName);
					Add(cmd, "@LastName", doctorLastName);
					Add(cmd, "@Specialty", (object?)doctorSpecialty ?? DBNull.Value);
					var result = await cmd.ExecuteScalarAsync();
					doctorId = (result is int idd) ? idd : System.Convert.ToInt32(result);
				}

				// Create visit
				int visitId;
				using (var cmd = db.CreateCommand())
				{
					cmd.Transaction = (DbTransaction)tx;
					cmd.CommandText = "Visit_Create";
					cmd.CommandType = CommandType.StoredProcedure;
					Add(cmd, "@PatientId", patientId);
					Add(cmd, "@DoctorId", doctorId);
					Add(cmd, "@VisitDate", visitDate);
					Add(cmd, "@VisitType", visitType);
					Add(cmd, "@Notes", (object?)notes ?? DBNull.Value);
					Add(cmd, "@DurationMinutes", durationMinutes);
					var result = await cmd.ExecuteScalarAsync();
					visitId = (result is int idv) ? idv : System.Convert.ToInt32(result);
				}

				await tx.CommitAsync();
				return (visitId, patientId, doctorId);
			}
			catch
			{
				await tx.RollbackAsync();
				throw;
			}
		}

		public async Task<(bool updated, int patientId, int doctorId)> UpdateByNamesAsync(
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
			int durationMinutes)
		{
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var tx = await db.BeginTransactionAsync();
			try
			{
				// Ensure patient
				int patientId;
				using (var cmd = db.CreateCommand())
				{
					cmd.Transaction = (DbTransaction)tx;
					cmd.CommandText = "Patient_EnsureByName";
					cmd.CommandType = CommandType.StoredProcedure;
					Add(cmd, "@FirstName", patientFirstName);
					Add(cmd, "@LastName", patientLastName);
					Add(cmd, "@Phone", (object?)patientPhone ?? DBNull.Value);
					Add(cmd, "@Email", (object?)patientEmail ?? DBNull.Value);
					var result = await cmd.ExecuteScalarAsync();
					patientId = (result is int idp) ? idp : System.Convert.ToInt32(result);
				}

				// Ensure doctor
				int doctorId;
				using (var cmd = db.CreateCommand())
				{
					cmd.Transaction = (DbTransaction)tx;
					cmd.CommandText = "Doctor_EnsureByName";
					cmd.CommandType = CommandType.StoredProcedure;
					Add(cmd, "@FirstName", doctorFirstName);
					Add(cmd, "@LastName", doctorLastName);
					Add(cmd, "@Specialty", (object?)doctorSpecialty ?? DBNull.Value);
					var result = await cmd.ExecuteScalarAsync();
					doctorId = (result is int idd) ? idd : System.Convert.ToInt32(result);
				}

				// Update visit
				bool updated;
				using (var cmd = db.CreateCommand())
				{
					cmd.Transaction = (DbTransaction)tx;
					cmd.CommandText = "Visit_Update";
					cmd.CommandType = CommandType.StoredProcedure;
					Add(cmd, "@Id", visitId);
					Add(cmd, "@PatientId", patientId);
					Add(cmd, "@DoctorId", doctorId);
					Add(cmd, "@VisitDate", visitDate);
					Add(cmd, "@VisitType", visitType);
					Add(cmd, "@Notes", (object?)notes ?? DBNull.Value);
					Add(cmd, "@DurationMinutes", durationMinutes);
					var rows = await cmd.ExecuteScalarAsync();
					updated = System.Convert.ToInt32(rows) > 0;
				}

				await tx.CommitAsync();
				return (updated, patientId, doctorId);
			}
			catch
			{
				await tx.RollbackAsync();
				throw;
			}
		}

		public async Task<IEnumerable<Visit>> GetConflictsAsync(int patientId, DateTime visitDate)
		{
			var list = new List<Visit>();
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Visit_GetConflicts";
			cmd.CommandType = CommandType.StoredProcedure;
			Add(cmd, "@PatientId", patientId);
			Add(cmd, "@VisitDate", visitDate);
			using var reader = await cmd.ExecuteReaderAsync();
			while (await reader.ReadAsync()) list.Add(Map(reader));
			return list;
		}

		private static void Add(IDbCommand cmd, string name, object value)
		{
			var p = cmd.CreateParameter(); p.ParameterName = name; p.Value = value; cmd.Parameters.Add(p);
		}

		private static Visit Map(IDataRecord r)
		{
			return new Visit
			{
				Id = r.GetInt32(0),
				PatientId = r.GetInt32(1),
				DoctorId = r.GetInt32(2),
				VisitDate = r.GetDateTime(3),
				VisitType = r.GetString(4),
				Notes = r.IsDBNull(5) ? null : r.GetString(5),
				DurationMinutes = r.GetInt32(6),
				Fee = r.FieldCount > 7 && !r.IsDBNull(7) ? r.GetInt32(7) : 0
			};
		}

		private sealed class VisitAggregateState
		{
			public Visit Visit { get; set; }
			public object Patient { get; set; }
			public object Doctor { get; set; }
		}

		private static async Task<VisitAggregateState> BuildStateAsync(DbConnection db, DbTransaction tx, Visit visit)
		{
			object patient = null;
			using (var p = db.CreateCommand())
			{
				p.Transaction = tx;
				p.CommandText = "Patient_GetById";
				p.CommandType = CommandType.StoredProcedure;
				Add(p, "@Id", visit.PatientId);
				using var r = await p.ExecuteReaderAsync();
				if (await r.ReadAsync())
				{
					patient = new
					{
						Id = r.GetInt32(0),
						FirstName = r.GetString(1),
						LastName = r.GetString(2),
						Phone = r.IsDBNull(3) ? null : r.GetString(3),
						Email = r.IsDBNull(4) ? null : r.GetString(4)
					};
				}
			}

			object doctor = null;
			using (var d = db.CreateCommand())
			{
				d.Transaction = tx;
				d.CommandText = "Doctor_GetById";
				d.CommandType = CommandType.StoredProcedure;
				Add(d, "@Id", visit.DoctorId);
				using var r2 = await d.ExecuteReaderAsync();
				if (await r2.ReadAsync())
				{
					doctor = new
					{
						Id = r2.GetInt32(0),
						FirstName = r2.GetString(1),
						LastName = r2.GetString(2),
						Specialty = r2.IsDBNull(3) ? null : r2.GetString(3)
					};
				}
			}

			return new VisitAggregateState { Visit = visit, Patient = patient, Doctor = doctor };
		}
	}
}
