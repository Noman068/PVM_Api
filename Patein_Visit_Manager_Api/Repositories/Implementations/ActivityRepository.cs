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
	public class ActivityRepository : IActivityRepository
	{
		private readonly ISqlConnectionFactory _factory;
		public ActivityRepository(ISqlConnectionFactory factory) { _factory = factory; }

		public async Task<IEnumerable<ActivityLog>> GetAllAsync()
		{
			var list = new List<ActivityLog>();
			try
			{
				using var conn = _factory.CreateConnection();
				var db = (DbConnection)conn;
				await db.OpenAsync();
				using var cmd = db.CreateCommand();
				cmd.CommandText = "Activity_GetAll";
				cmd.CommandType = CommandType.StoredProcedure;
				using var reader = await cmd.ExecuteReaderAsync();
				while (await reader.ReadAsync())
				{
					try
					{
						list.Add(new ActivityLog
						{
							Id = reader.GetInt32(0),
							Action = reader.GetString(1),
							Performed = reader.GetBoolean(2),
							Role = reader.GetString(3),
							Timestamp = reader.GetDateTime(4),
							Details = reader.IsDBNull(5) ? "" : reader.GetString(5),
							UserId = reader.IsDBNull(6) ? "" : reader.GetString(6)
						});
					}
					catch (Exception ex)
					{
						// Log individual row reading errors but continue
						Console.WriteLine($"Error reading activity log row: {ex.Message}");
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error in ActivityRepository.GetAllAsync: {ex.Message}");
				throw;
			}
			return list;
		}
	}
}
