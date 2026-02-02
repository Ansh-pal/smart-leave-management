namespace SmartLeaveManagement.API.DTOs.Leave
{
    public class CalendarEventDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty; // e.g., Reason + Status
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
