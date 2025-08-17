// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Data.SqlClient;
using Patein_Visit_Manager_Api.Models.Domain;
using Patein_Visit_Manager_Api.Repositories.Interfaces;
using Patein_Visit_Manager_Api.Data;

namespace Patein_Visit_Manager_Api.Services
{
	public interface IAuthService
	{
		Task<int> RegisterAsync(string username, string password, string role);
		Task<(string token, string role)> LoginAsync(string username, string password);
	}

	public class AuthService : IAuthService
	{
		private readonly IAuthRepository _repo;
		private readonly IConfiguration _config;
        private readonly ISqlConnectionFactory _factory;

		public AuthService(IAuthRepository repo, IConfiguration config, ISqlConnectionFactory factory)
		{
			_repo = repo;
			_config = config;
            _factory = factory;
		}

		public async Task<int> RegisterAsync(string username, string password, string role)
		{
			var existing = await _repo.GetByUsernameAsync(username);
			if (existing != null) throw new InvalidOperationException("User exists");
			if (string.IsNullOrWhiteSpace(role)) throw new InvalidOperationException("Role required");
			var normalizedRole = role.Trim();
			// Ensure role exists in DB (for custom roles). Built-ins are allowed as-is.
			if (normalizedRole != "Admin" && normalizedRole != "Receptionist")
			{
				await EnsureRoleExistsAsync(normalizedRole);
			}
			var user = new User
			{
				Username = username,
				PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
				Role = normalizedRole
			};
			return await _repo.RegisterAsync(user);
		}

		public async Task<(string token, string role)> LoginAsync(string username, string password)
		{
			var user = await _repo.GetByUsernameAsync(username);
			if (user == null) return (null, null);
			if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash)) return (null, null);
			var token = GenerateToken(user);
			return (token, user.Role);
		}

		private string GenerateToken(User user)
		{
			var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
			var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
			var claims = new[]
			{
				new Claim(JwtRegisteredClaimNames.Sub, user.Username),
				new Claim(ClaimTypes.Name, user.Username),
				new Claim(ClaimTypes.Role, user.Role)
			};
			var token = new JwtSecurityToken(
				issuer: _config["Jwt:Issuer"],
				audience: _config["Jwt:Audience"],
				claims: claims,
				expires: DateTime.UtcNow.AddMinutes(int.Parse(_config["Jwt:ExpiresMinutes"]!)),
				signingCredentials: creds
			);
			return new JwtSecurityTokenHandler().WriteToken(token);
		}

		private async Task<bool> RoleExistsAsync(string roleName)
		{
			using var conn = _factory.CreateConnection();
			var db = (SqlConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "SELECT 1 FROM Roles WHERE Name=@n";
			cmd.Parameters.Add(new SqlParameter("@n", roleName));
			var result = await cmd.ExecuteScalarAsync();
			return result != null;
		}

		private async Task EnsureRoleExistsAsync(string roleName)
		{
			using var conn = _factory.CreateConnection();
			var db = (SqlConnection)conn;
			await db.OpenAsync();
			using var cmd = db.CreateCommand();
			cmd.CommandText = "IF NOT EXISTS (SELECT 1 FROM Roles WHERE Name=@n) INSERT INTO Roles(Name) VALUES(@n);";
			cmd.Parameters.Add(new SqlParameter("@n", roleName));
			await cmd.ExecuteNonQueryAsync();
		}
	}
}
