using Microsoft.EntityFrameworkCore;
using SmartLeaveManagement.API.Data;
using SmartLeaveManagement.API.DTOs.Leave;
using SmartLeaveManagement.API.Models;
using SmartLeaveManagement.API.Common;

namespace SmartLeaveManagement.API.Services
{
    public class LeaveService : ILeaveService
    {
        private readonly AppDbContext _db;
        public LeaveService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<(bool Ok, string? Error)> ValidateAsync(int userId, DateTime start, DateTime end)
        {
            if (end.Date < start.Date)
                return (false, "End date cannot be before start date");

            // Overlap check with Pending/Approved
            var hasOverlap = await _db.LeaveRequests
                .AnyAsync(l => l.UserId == userId && (l.Status == LeaveStatus.Pending || l.Status == LeaveStatus.Approved)
                    && l.StartDate.Date <= end.Date && start.Date <= l.EndDate.Date);

            if (hasOverlap)
                return (false, "Leave overlaps with an existing request");

            return (true, null);
        }

        public async Task<LeaveRequest> ApplyAsync(int userId, LeaveApplyRequestDto dto)
        {
            // Validate input
            if (dto == null)
                throw new InvalidOperationException("Leave request data is required");

            if (string.IsNullOrWhiteSpace(dto.Reason))
                throw new InvalidOperationException("Reason is required");

            var validation = await ValidateAsync(userId, dto.StartDate, dto.EndDate);
            if (!validation.Ok)
                throw new InvalidOperationException(validation.Error);

            var entity = new LeaveRequest
            {
                UserId = userId,
                StartDate = dto.StartDate.Date,
                EndDate = dto.EndDate.Date,
                Reason = dto.Reason,
                Status = LeaveStatus.Pending,
                AppliedAt = DateTime.UtcNow
            };

            try
            {
                _db.LeaveRequests.Add(entity);
                await _db.SaveChangesAsync();
                return entity;
            }
            catch (DbUpdateException ex)
            {
                throw new InvalidOperationException("Failed to save leave request to database", ex);
            }
        }

        public async Task<IEnumerable<LeaveRequest>> GetMyAsync(int userId)
        {
            return await _db.LeaveRequests
                .Where(l => l.UserId == userId)
                .OrderByDescending(l => l.AppliedAt)
                .ToListAsync();
        }

        public async Task<LeaveSummaryDto> GetMySummaryAsync(int userId)
        {
            var items = await _db.LeaveRequests.Where(l => l.UserId == userId).ToListAsync();
            var summary = new LeaveSummaryDto
            {
                Total = items.Count,
                Pending = items.Count(l => l.Status == LeaveStatus.Pending),
                Approved = items.Count(l => l.Status == LeaveStatus.Approved),
                Rejected = items.Count(l => l.Status == LeaveStatus.Rejected),
                UpcomingCount = items.Count(l => l.Status == LeaveStatus.Approved && l.StartDate.Date >= DateTime.UtcNow.Date)
            };
            return summary;
        }

        public async Task<IEnumerable<CalendarEventDto>> GetMyCalendarAsync(int userId)
        {
            var items = await _db.LeaveRequests
                .Where(l => l.UserId == userId)
                .OrderBy(l => l.StartDate)
                .ToListAsync();
            return items.Select(l => new CalendarEventDto
            {
                Id = l.Id,
                Title = $"{l.Reason} ({l.Status})",
                Start = l.StartDate,
                End = l.EndDate,
                Status = l.Status
            });
        }
    }
}
