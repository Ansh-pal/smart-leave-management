namespace SmartLeaveManagement.API.DTOs.Manager
{
    public class EmployeeDto
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string? FullName { get; set; }
        public string Role { get; set; } = string.Empty;
        public int? ManagerId { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
