namespace UCITMS.Models
{
    #region For Employee Dashboard
    public class GetEmpDashboardDTO
    {
        public string? LastTSDate { get; set; }
    }

    public class GetLastestTSHours
    {
        public int? Hours { get; set; }
        public int? Minutes { get; set; }
    }
    #endregion

    #region For Manager Dashboard

        #region Pending Approval Count
        public class GetPendingApprovalCountDTO
        {
            public int? TotalPendingLeavesCount { get; set; }
            public int? TotalPendingTSCount { get; set; }
        }
        #endregion

        #region Managed Users
        public class GetManagedUsersDTO
        {
            public int UserID { get; set; }
            public string Username { get; set; }
            public bool IsPrimary { get; set; }
            public bool IsSecondary { get; set; }

        }
        #endregion

        #region Delegate Timespan
    public class GetDelegateTimeSpanDTO
    {
        public string? DelegateTimeSpan { get; set; }
    }
    #endregion

    #region Manager Defualter

    public class GetManagerDefaulterDTO
    {
        public int ManagerId { get; set; }
        public int? UserId { get; set; }
        public string Manager { get; set; }
        public string? User { get; set; }
        public string? Duration { get; set; }
        public DateTime? StartDate { get; set; }
        public bool? hasDraft { get; set; }
        public bool? hasSubmitted { get; set; }
        public bool? hasDefaulted { get; set; }
    
    }

    #endregion 

    #endregion

    #region For HR Dashboard

    #region Get Defaulter Count
    public class GetDefaulterCountDTO
        {
            public int DefaultersCount { get; set; }
        }
    #endregion

    #region Get Missing Approver Count
        public class UsersNoApproverCountDTO
        {
            public int? NoApproverCount { get; set; }
            public int? NoSecApproverCount { get; set; }

        }
    #endregion

    #region Get Employee Leave Dates
    public class GETEmployeeLeaveDatesDTO
    {
        public int RequestID { get; set; }
        public DateTime RequestDate { get; set; }
        public int UserID { get; set; }
        public string Name { get; set; }
        public int LeaveTypeID { get; set; }
        public string LeaveName { get; set; }
        public string ColorCode { get; set; }
        public DateTime LeaveStartDate { get; set; }
        public DateTime LeaveEndDate { get; set; }
        public DateTime LeaveDate { get; set; }
        public string DayType { get; set; }
        public string Reason { get; set; }
        public decimal TotalDays { get; set; }
    }
    #endregion

    #region Get Office Attendance
    public class GETOfficeAttendanceDTO
    {
        public int? UserID { get; set; }
        public string UserName { get; set; }
        public int? LeaveTypeID { get; set; }
        public string LeaveName { get; set; }
        public string DayType { get; set; }
        public DateTime? LeaveDate { get; set; }
        public int? OnLeave { get; set; }
        public int? PresentToday {  get; set; }
    }
    #endregion

    #endregion

    #region Get employee defaults
    public class GetEmpDefaultsDTO
    {
        public string? TimesheetDuration { get; set; }
    }
    #endregion
}
