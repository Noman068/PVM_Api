// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using System.Data;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace Patein_Visit_Manager_Api.Data
{
	public static class DbInitializer
	{
		public static void Initialize(IConfiguration config)
		{
			var master = config.GetConnectionString("MasterConnection");
			var target = config.GetConnectionString("DefaultConnection");
			EnsureDatabaseExists(master, target);
			var sqlRoot = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "docs", "sql");
			// Create DB explicitly too (idempotent)
			RunScript(master, Path.Combine(sqlRoot, "01_create_database.sql"));
			RunScript(target, Path.Combine(sqlRoot, "02_create_tables.sql"));
			// Procedures
			var procsDir = Path.Combine(sqlRoot, "procs");
			if (Directory.Exists(procsDir))
			{
				foreach (var file in Directory.GetFiles(procsDir, "*.sql"))
				{
					RunScript(target, file);
				}
			}
			RunScript(target, Path.Combine(sqlRoot, "03_seed_data.sql"));
		}

		private static void EnsureDatabaseExists(string masterConn, string targetConn)
		{
			var builder = new SqlConnectionStringBuilder(targetConn);
			var dbName = builder.InitialCatalog;
			using var conn = new SqlConnection(masterConn);
			conn.Open();
			using var cmd = conn.CreateCommand();
			cmd.CommandText = $"IF DB_ID('{dbName}') IS NULL CREATE DATABASE [{dbName}]";
			cmd.ExecuteNonQuery();
		}

		private static void RunScript(string connectionString, string scriptPath)
		{
			if (!File.Exists(scriptPath)) return;
			var script = File.ReadAllText(scriptPath);
			var batches = Regex.Split(script, @"^GO\s*;$|^GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
			using var conn = new SqlConnection(connectionString);
			conn.Open();
			foreach (var batch in batches)
			{
				var sql = batch.Trim();
				if (string.IsNullOrWhiteSpace(sql)) continue;
				using var cmd = conn.CreateCommand();
				cmd.CommandText = sql;
				cmd.ExecuteNonQuery();
			}
		}
	}
}
