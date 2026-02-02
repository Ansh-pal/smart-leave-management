using SmartLeaveManagement.API.DTOs.Manager;
using SmartLeaveManagement.API.Models;

namespace SmartLeaveManagement.API.Services
{
    public interface IManagerService
    {
        Task<IEnumerable<LeaveRequest>> GetPendingForTeamAsync(int managerId);
        Task<(bool Ok, string? Error)> ApproveAsync(int managerId, int leaveRequestId);
        Task<(bool Ok, string? Error)> RejectAsync(int managerId, int leaveRequestId);
        
        /// <summary>
        /// Gets all employees assigned to a specific manager.
        /// Filters by Role == "Employee" AND ManagerId == managerId.
        /// </summary>
        Task<IEnumerable<EmployeeDto>> GetEmployeesByManagerAsync(int managerId);
        
        Task<IEnumerable<EmployeeDto>> GetAllEmployeesAsync();
        Task<IEnumerable<(int Id, string Email, string Role)>> GetAllUsersWithRolesAsync();
    }
}
