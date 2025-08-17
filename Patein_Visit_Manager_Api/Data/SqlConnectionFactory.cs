// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using System.Data;
using Microsoft.Data.SqlClient;

namespace Patein_Visit_Manager_Api.Data
{
	public interface ISqlConnectionFactory
	{
		IDbConnection CreateConnection();
	}

	public class SqlConnectionFactory : ISqlConnectionFactory
	{
		private readonly string _connectionString;

		public SqlConnectionFactory(string connectionString)
		{
			_connectionString = connectionString;
		}

		public IDbConnection CreateConnection()
		{
			return new SqlConnection(_connectionString);
		}
	}
}
