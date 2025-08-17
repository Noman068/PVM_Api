// Author: Noman Nawaz Cheema
// Date: 2025-08-16

using Microsoft.AspNetCore.Authorization;

namespace Patein_Visit_Manager_Api.Authorization
{
	public sealed class PermissionRequirement : IAuthorizationRequirement
	{
		public string Permission { get; }
		public PermissionRequirement(string permission)
		{
			Permission = permission;
		}
	}
}


