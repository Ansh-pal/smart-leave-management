using SmartLeaveManagement.API.DTOs.Leave;
using SmartLeaveManagement.API.Models;

namespace SmartLeaveManagement.API.Services
{
    public interface ILeaveService
    {
        Task<(bool Ok, string? Error)> ValidateAsync(int userId, DateTime start, DateTime end);
        Task<LeaveRequest> ApplyAsync(int userId, LeaveApplyRequestDto dto);
        Task<IEnumerable<LeaveRequest>> GetMyAsync(int userId);
        Task<LeaveSummaryDto> GetMySummaryAsync(int userId);
        Task<IEnumerable<CalendarEventDto>> GetMyCalendarAsync(int userId);
    }
}
