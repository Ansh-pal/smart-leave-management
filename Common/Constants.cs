namespace SmartLeaveManagement.API.Common
{
    public static class Roles
    {
        public const string Employee = "Employee";
        public const string Manager = "Manager";
    }

    public static class LeaveStatus
    {
        public const string Pending = "Pending";
        public const string Approved = "Approved";
        public const string Rejected = "Rejected";
    }

    public static class DefaultValues
    {
        /// <summary>
        /// Default manager ID assigned to all new employees during registration
        /// </summary>
        public const int DefaultManagerId = 1;
    }
}
