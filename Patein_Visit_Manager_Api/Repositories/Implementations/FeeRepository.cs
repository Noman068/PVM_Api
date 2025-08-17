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
	public class FeeRepository : IFeeRepository
	{
		private readonly ISqlConnectionFactory _factory;
		public FeeRepository(ISqlConnectionFactory factory) { _factory = factory; }

		public async Task<IEnumerable<Fee>> GetAllAsync()
		{
			var list = new List<Fee>();
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Fee_GetAll";
			cmd.CommandType = CommandType.StoredProcedure;
			using var reader = await cmd.ExecuteReaderAsync();
			while (await reader.ReadAsync()) list.Add(new Fee { Id = reader.GetInt32(0), VisitType = reader.GetString(1), Price = reader.GetInt32(2) });
			return list;
		}

		public async Task<Fee> GetByTypeAsync(string visitType)
		{
			using var conn = _factory.CreateConnection();
			var db = (DbConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "Fee_GetByType";
			cmd.CommandType = CommandType.StoredProcedure;
			var p = cmd.CreateParameter(); p.ParameterName = "@VisitType"; p.Value = visitType; cmd.Parameters.Add(p);
			using var reader = await cmd.ExecuteReaderAsync();
			if (await reader.ReadAsync()) return new Fee { Id = reader.GetInt32(0), VisitType = reader.GetString(1), Price = reader.GetInt32(2) };
			return null;
		}
	}
}
