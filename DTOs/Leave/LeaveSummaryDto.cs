namespace SmartLeaveManagement.API.DTOs.Leave
{
    public class LeaveSummaryDto
    {
        public int Total { get; set; }
        public int Pending { get; set; }
        public int Approved { get; set; }
        public int Rejected { get; set; }
        public int UpcomingCount { get; set; }
    }
}
