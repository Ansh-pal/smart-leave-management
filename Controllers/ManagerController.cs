using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLeaveManagement.API.Services;
using System.Security.Claims;
using SmartLeaveManagement.API.Common;
using System.IdentityModel.Tokens.Jwt;

namespace SmartLeaveManagement.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ManagerController : ControllerBase
    {
        private readonly IManagerService _managerService;
        public ManagerController(IManagerService managerService)
        {
            _managerService = managerService;
        }

        private ActionResult<int> GetManagerId()
        {
            // Try standard JWT "sub" claim first (most reliable)
            var subClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
            if (!string.IsNullOrEmpty(subClaim) && int.TryParse(subClaim, out int managerIdFromSub))
            {
                return managerIdFromSub;
            }

            // Fallback to ClaimTypes.NameIdentifier
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(idClaim) && int.TryParse(idClaim, out int managerId))
            {
                return managerId;
            }

            return Unauthorized(new { error = "User ID claim not found or invalid" });
        }

        /// <summary>
        /// DIAGNOSTIC ONLY: Gets all users with their roles.
        /// Helps debug why employees aren't showing up.
        /// Accessible only to managers.
        /// </summary>
        [HttpGet("debug/all-users-roles")]
        [Authorize(Roles = Roles.Manager)]
        public async Task<ActionResult> GetAllUsersForDebug()
        {
            var allUsers = await _managerService.GetAllUsersWithRolesAsync();
            
            return Ok(new
            {
                message = "DIAGNOSTIC: All users in system with roles",
                totalUsers = allUsers.Count(),
                users = allUsers.Select(u => new
                {
                    u.Id,
                    u.Email,
                    u.Role,
                    roleMatch = u.Role == "Employee" ? "✅ MATCHES Employee" : "❌ NOT Employee"
                })
            });
        }

        /// <summary>
        /// Gets ALL employees in the system (not just those assigned to logged-in manager).
        /// Filters ONLY by Role == "Employee" and ignores ManagerId completely.
        /// Handles inconsistent Role values (spaces, case differences).
        /// Accessible only to users with Manager role.
        /// Returns: Id, Email, FullName, Role, ManagerId, CreatedAt (no passwords).
        /// </summary>
        [HttpGet("employees")]
        [Authorize(Roles = Roles.Manager)]
        public async Task<ActionResult> GetAllEmployees()
        {
            try
            {
                // Extract manager ID from JWT token (for logging purposes only)
                var managerIdResult = GetManagerId();
                if (managerIdResult.Result is UnauthorizedObjectResult)
                {
                    return managerIdResult.Result;
                }

                int managerId = managerIdResult.Value;
                Console.WriteLine($"[ManagerController] Manager {managerId} requesting ALL employees (ignoring ManagerId filter)");

                // Get ALL employees in the system regardless of ManagerId assignment
                var employees = await _managerService.GetAllEmployeesAsync();

                // Handle empty list with appropriate response
                if (!employees.Any())
                {
                    Console.WriteLine($"[ManagerController] No employees found in system");
                    return Ok(new
                    {
                        count = 0,
                        message = "No employees found in the system",
                        employees = new List<object>()
                    });
                }

                // Return all employees with count
                Console.WriteLine($"[ManagerController] Returning {employees.Count()} total employees");
                return Ok(new
                {
                    count = employees.Count(),
                    message = $"Successfully retrieved {employees.Count()} employee(s)",
                    employees = employees
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ManagerController] Error getting employees: {ex.Message}");
                return StatusCode(500, new
                {
                    error = "An error occurred while retrieving employees",
                    message = ex.Message
                });
            }
        }

        [HttpGet("leave/pending")]
        [Authorize(Roles = Roles.Manager)]
        public async Task<ActionResult> GetPending()
        {
            var managerIdResult = GetManagerId();
            if (managerIdResult.Result is UnauthorizedObjectResult)
                return managerIdResult.Result;

            var items = await _managerService.GetPendingForTeamAsync(managerIdResult.Value);
            return Ok(items.Select(l => new
            {
                l.Id,
                EmployeeEmail = l.User!.Email,
                l.StartDate,
                l.EndDate,
                l.Reason,
                l.Status
            }));
        }

        [HttpPost("leave/{id}/approve")]
        [Authorize(Roles = Roles.Manager)]
        public async Task<ActionResult> Approve(int id)
        {
            var managerIdResult = GetManagerId();
            if (managerIdResult.Result is UnauthorizedObjectResult)
                return managerIdResult.Result;

            var result = await _managerService.ApproveAsync(managerIdResult.Value, id);
            if (!result.Ok)
            {
                if (result.Error == "Leave request not found") return NotFound(new { error = result.Error });
                if (result.Error == "Request is already finalized") return Conflict(new { error = result.Error });
                return Forbid(result.Error);
            }
            return Ok();
        }

        [HttpPost("leave/{id}/reject")]
        [Authorize(Roles = Roles.Manager)]
        public async Task<ActionResult> Reject(int id)
        {
            var managerIdResult = GetManagerId();
            if (managerIdResult.Result is UnauthorizedObjectResult)
                return managerIdResult.Result;

            var result = await _managerService.RejectAsync(managerIdResult.Value, id);
            if (!result.Ok)
            {
                if (result.Error == "Leave request not found") return NotFound(new { error = result.Error });
                if (result.Error == "Request is already finalized") return Conflict(new { error = result.Error });
                return Forbid(result.Error);
            }
            return Ok();
        }
    }
}
