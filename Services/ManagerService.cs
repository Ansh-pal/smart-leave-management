using Microsoft.EntityFrameworkCore;
using SmartLeaveManagement.API.Data;
using SmartLeaveManagement.API.DTOs.Manager;
using SmartLeaveManagement.API.Models;
using SmartLeaveManagement.API.Common;

namespace SmartLeaveManagement.API.Services
{
    public class ManagerService : IManagerService
    {
        private readonly AppDbContext _db;
        public ManagerService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<IEnumerable<LeaveRequest>> GetPendingForTeamAsync(int managerId)
        {
            return await _db.LeaveRequests
                .Include(l => l.User)
                .Where(l => l.Status == LeaveStatus.Pending && l.User!.ManagerId == managerId)
                .OrderBy(l => l.StartDate)
                .ToListAsync();
        }

        public async Task<(bool Ok, string? Error)> ApproveAsync(int managerId, int leaveRequestId)
        {
            var leave = await _db.LeaveRequests.Include(l => l.User).FirstOrDefaultAsync(l => l.Id == leaveRequestId);
            if (leave == null) return (false, "Leave request not found");
            if (leave.User == null || leave.User.ManagerId != managerId) return (false, "Not authorized to approve this request");
            if (leave.Status != LeaveStatus.Pending) return (false, "Request is already finalized");

            leave.Status = LeaveStatus.Approved;
            await _db.SaveChangesAsync();
            return (true, null);
        }

        public async Task<(bool Ok, string? Error)> RejectAsync(int managerId, int leaveRequestId)
        {
            var leave = await _db.LeaveRequests.Include(l => l.User).FirstOrDefaultAsync(l => l.Id == leaveRequestId);
            if (leave == null) return (false, "Leave request not found");
            if (leave.User == null || leave.User.ManagerId != managerId) return (false, "Not authorized to reject this request");
            if (leave.Status != LeaveStatus.Pending) return (false, "Request is already finalized");

            leave.Status = LeaveStatus.Rejected;
            await _db.SaveChangesAsync();
            return (true, null);
        }

        /// <summary>
        /// Gets all employees assigned to a specific manager.
        /// Filters by: Role == "Employee" AND ManagerId == managerId.
        /// Returns only safe public fields (no passwords).
        /// </summary>
        public async Task<IEnumerable<EmployeeDto>> GetEmployeesByManagerAsync(int managerId)
        {
            // Log for debugging
            Console.WriteLine($"[ManagerService] Getting employees for managerId: {managerId}");

            var employees = await _db.Users
                .Where(u => u.Role == "Employee" && u.ManagerId == managerId)
                .Select(u => new EmployeeDto
                {
                    Id = u.Id,
                    Email = u.Email,
                    FullName = u.FullName,
                    Role = u.Role,
                    ManagerId = u.ManagerId,
                    CreatedAt = u.CreatedAt
                })
                .OrderBy(e => e.FullName)
                .ToListAsync();

            // Log results for debugging
            Console.WriteLine($"[ManagerService] Found {employees.Count} employees for managerId: {managerId}");

            return employees;
        }

        /// <summary>
        /// Gets ALL employees in the system regardless of ManagerId assignment.
        /// Filters ONLY by Role == "Employee" (normalized: trimmed and case-insensitive).
        /// Returns: Id, Email, FullName, Role, ManagerId, CreatedAt.
        /// Does NOT return PasswordHash or any sensitive data.
        /// 
        /// Purpose: Allows managers to see all employees in the system, including:
        /// - Employees with ManagerId = 1
        /// - Employees with ManagerId = NULL
        /// - Employees with any other ManagerId value
        /// - Handles inconsistent Role values (' Employee', 'employee', etc.)
        /// </summary>
        public async Task<IEnumerable<EmployeeDto>> GetAllEmployeesAsync()
        {
            Console.WriteLine("[ManagerService] Getting ALL employees (ignoring ManagerId filter)");

            // Get all users and filter by normalized Role
            var employees = await _db.Users
                .Where(u => u.Role.Trim().ToLower() == "employee")
                .Select(u => new EmployeeDto
                {
                    Id = u.Id,
                    Email = u.Email,
                    FullName = u.FullName,
                    Role = u.Role,
                    ManagerId = u.ManagerId,
                    CreatedAt = u.CreatedAt
                })
                .OrderBy(e => e.FullName)
                .ToListAsync();

            Console.WriteLine($"[ManagerService] Found {employees.Count} total employees in system");
            return employees;
        }

        /// <summary>
        /// Diagnostic method to verify all users in database with their roles.
        /// INTERNAL USE ONLY - helps debug employee visibility issues.
        /// </summary>
        public async Task<IEnumerable<(int Id, string Email, string Role)>> GetAllUsersWithRolesAsync()
        {
            return await _db.Users
                .Select(u => new { u.Id, u.Email, u.Role })
                .ToListAsync()
                .ContinueWith(task => task.Result.Select(u => (u.Id, u.Email, u.Role)));
        }
    }
}
