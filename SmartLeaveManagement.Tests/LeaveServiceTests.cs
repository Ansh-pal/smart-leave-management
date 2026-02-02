using Microsoft.EntityFrameworkCore;
using SmartLeaveManagement.API.Data;
using SmartLeaveManagement.API.Models;
using SmartLeaveManagement.API.Services;
using SmartLeaveManagement.API.DTOs.Leave;

namespace SmartLeaveManagement.Tests
{
    public class Program
    {
        public static async Task Main()
        {
            await LeaveService_Validate_EndBeforeStart_Fails();
            await LeaveService_Validate_Overlap_Fails();
            await LeaveService_Validate_ValidRange_Passes();
            await LeaveService_Apply_Creates_Pending();
            Console.WriteLine("LeaveService tests passed");

            await ManagerService_Approve_Succeeds_For_Manager();
            await ManagerService_Approve_Fails_If_Not_Pending();
            await ManagerService_Reject_Fails_For_Wrong_Manager();
            Console.WriteLine("ManagerService tests passed");
        }

        private static AppDbContext CreateDb()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new AppDbContext(options);
        }

        static async Task LeaveService_Validate_EndBeforeStart_Fails()
        {
            var db = CreateDb();
            var sut = new LeaveService(db);
            var (ok, error) = await sut.ValidateAsync(1, new DateTime(2026,1,10), new DateTime(2026,1,9));
            if (ok || error != "End date cannot be before start date") throw new Exception("EndBeforeStart test failed");
        }

        static async Task LeaveService_Validate_Overlap_Fails()
        {
            var db = CreateDb();
            db.LeaveRequests.Add(new LeaveRequest
            {
                UserId = 1,
                StartDate = new DateTime(2026,1,10),
                EndDate = new DateTime(2026,1,12),
                Status = "Approved"
            });
            await db.SaveChangesAsync();

            var sut = new LeaveService(db);
            var (ok, error) = await sut.ValidateAsync(1, new DateTime(2026,1,11), new DateTime(2026,1,13));
            if (ok || error != "Leave overlaps with an existing request") throw new Exception("Overlap test failed");
        }

        static async Task LeaveService_Validate_ValidRange_Passes()
        {
            var db = CreateDb();
            var sut = new LeaveService(db);
            var (ok, error) = await sut.ValidateAsync(1, new DateTime(2026,2,1), new DateTime(2026,2,3));
            if (!ok || error != null) throw new Exception("ValidRange test failed");
        }

        static async Task LeaveService_Apply_Creates_Pending()
        {
            var db = CreateDb();
            var sut = new LeaveService(db);
            var dto = new LeaveApplyRequestDto
            {
                StartDate = new DateTime(2026,3,1),
                EndDate = new DateTime(2026,3,2),
                Reason = "Family event"
            };
            var entity = await sut.ApplyAsync(5, dto);
            if (entity.Status != "Pending" || entity.UserId != 5) throw new Exception("Apply creates pending failed");
        }

        static async Task ManagerService_Approve_Succeeds_For_Manager()
        {
            var db = CreateDb();
            var manager = new User { Id = 1, Email = "m@example.com", Role = "Manager" };
            var employee = new User { Id = 2, Email = "e@example.com", Role = "Employee", ManagerId = 1 };
            db.Users.AddRange(manager, employee);
            var leave = new LeaveRequest { Id = 10, UserId = 2, StartDate = DateTime.UtcNow.Date, EndDate = DateTime.UtcNow.Date.AddDays(1), Status = "Pending" };
            db.LeaveRequests.Add(leave);
            await db.SaveChangesAsync();

            var sut = new ManagerService(db);
            var result = await sut.ApproveAsync(1, 10);
            if (!result.Ok || leave.Status != "Approved") throw new Exception("Manager approve failed");
        }

        static async Task ManagerService_Approve_Fails_If_Not_Pending()
        {
            var db = CreateDb();
            var manager = new User { Id = 1, Email = "m@example.com", Role = "Manager" };
            var employee = new User { Id = 2, Email = "e@example.com", Role = "Employee", ManagerId = 1 };
            db.Users.AddRange(manager, employee);
            var leave = new LeaveRequest { Id = 11, UserId = 2, StartDate = DateTime.UtcNow.Date, EndDate = DateTime.UtcNow.Date.AddDays(1), Status = "Approved" };
            db.LeaveRequests.Add(leave);
            await db.SaveChangesAsync();

            var sut = new ManagerService(db);
            var result = await sut.ApproveAsync(1, 11);
            if (result.Ok || result.Error != "Request is already finalized") throw new Exception("Approve non-pending failed");
        }

        static async Task ManagerService_Reject_Fails_For_Wrong_Manager()
        {
            var db = CreateDb();
            var manager = new User { Id = 1, Email = "m@example.com", Role = "Manager" };
            var otherManager = new User { Id = 3, Email = "o@example.com", Role = "Manager" };
            var employee = new User { Id = 2, Email = "e@example.com", Role = "Employee", ManagerId = 3 };
            db.Users.AddRange(manager, otherManager, employee);
            var leave = new LeaveRequest { Id = 12, UserId = 2, StartDate = DateTime.UtcNow.Date, EndDate = DateTime.UtcNow.Date.AddDays(1), Status = "Pending" };
            db.LeaveRequests.Add(leave);
            await db.SaveChangesAsync();

            var sut = new ManagerService(db);
            var result = await sut.RejectAsync(1, 12);
            if (result.Ok || result.Error != "Not authorized to reject this request") throw new Exception("Reject wrong manager failed");
        }
    }
}
