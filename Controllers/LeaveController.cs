using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartLeaveManagement.API.DTOs.Leave;
using SmartLeaveManagement.API.Services;
using System.Security.Claims;
using SmartLeaveManagement.API.Common;
using System.IdentityModel.Tokens.Jwt;

namespace SmartLeaveManagement.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LeaveController : ControllerBase
    {
        private readonly ILeaveService _leaveService;
        public LeaveController(ILeaveService leaveService)
        {
            _leaveService = leaveService;
        }

        private ActionResult<int> GetUserId()
        {
            // Try standard JWT "sub" claim first (most reliable)
            var subClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
            if (!string.IsNullOrEmpty(subClaim) && int.TryParse(subClaim, out int userIdFromSub))
            {
                return userIdFromSub;
            }

            // Fallback to ClaimTypes.NameIdentifier
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(idClaim) && int.TryParse(idClaim, out int userId))
            {
                return userId;
            }

            return Unauthorized(new { error = "User ID claim not found or invalid" });
        }

        [HttpPost]
        [Authorize]
        public async Task<ActionResult<LeaveResponseDto>> Apply([FromBody] LeaveApplyRequestDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userIdResult = GetUserId();
            if (userIdResult.Result is UnauthorizedObjectResult)
                return userIdResult.Result;

            try
            {
                var entity = await _leaveService.ApplyAsync(userIdResult.Value, dto);
                var result = new LeaveResponseDto
                {
                    Id = entity.Id,
                    StartDate = entity.StartDate,
                    EndDate = entity.EndDate,
                    Reason = entity.Reason,
                    Status = entity.Status,
                    AppliedAt = entity.AppliedAt
                };
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "An error occurred while processing your request" });
            }
        }

        [HttpGet("my")]
        [Authorize]
        public async Task<ActionResult<IEnumerable<LeaveResponseDto>>> My()
        {
            var userIdResult = GetUserId();
            if (userIdResult.Result is UnauthorizedObjectResult)
                return userIdResult.Result;

            var items = await _leaveService.GetMyAsync(userIdResult.Value);
            var result = items.Select(entity => new LeaveResponseDto
            {
                Id = entity.Id,
                StartDate = entity.StartDate,
                EndDate = entity.EndDate,
                Reason = entity.Reason,
                Status = entity.Status,
                AppliedAt = entity.AppliedAt
            });
            return Ok(result);
        }

        [HttpGet("my/summary")]
        [Authorize]
        public async Task<ActionResult<LeaveSummaryDto>> MySummary()
        {
            var userIdResult = GetUserId();
            if (userIdResult.Result is UnauthorizedObjectResult)
                return userIdResult.Result;

            var summary = await _leaveService.GetMySummaryAsync(userIdResult.Value);
            return Ok(summary);
        }

        [HttpGet("my/calendar")]
        [Authorize]
        public async Task<ActionResult<IEnumerable<CalendarEventDto>>> MyCalendar()
        {
            var userIdResult = GetUserId();
            if (userIdResult.Result is UnauthorizedObjectResult)
                return userIdResult.Result;

            var events = await _leaveService.GetMyCalendarAsync(userIdResult.Value);
            return Ok(events);
        }
    }
}
