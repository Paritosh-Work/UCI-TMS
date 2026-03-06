using System.ComponentModel.DataAnnotations;
using UCITMS.Common;

namespace UCITMS.Models
{
    #region Notification Object
    public class NotificationDTO
    {
        
        //public string? from { get; set; }
        public string to { get; set; }
        public string subject { get; set; }
        public string body { get; set; }
        public string cc { get; set; }
        public string bcc { get; set; }
        public string EmailCategory { get; set; }
    }
    #endregion


    #region approver Mail

    public class ApprovalEmailItem
    {
        public approver Primaryapprover { get; set; }
        public List<approver>? Secondaryapprover { get; set; }
        public List<TimeSheetItems>? TimesheetItems { get; set; }


    }
    public class approver
    {
        public int UserId { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
 
    }
    public class TimeSheetItems
    {
        public int WorkflowId { get; set; }

        public int TimesheetID { get; set; }

        public string EmployeeName { get; set; }

        public DateOnly StartDate { get; set; }

        public DateOnly EndDate { get; set; }

        public int Hours { get; set; }

        public DateTime SubmittedOn { get; set; }

        public string? SubmissionComment { get; set; }
        public string DisplayTitle { get; set; }
    }

    public class RejectEmail
    {
        public string EmployeeName { get; set; }
        public string ManagerName { get; set; }

        public string EmployeeEmail { get; set; }
        public string TimesheetDuration { get; set; }

        public string? RejectionComment { get; set; }


    }
    #endregion

    #region Capture Notification
    public class CaptureNotificationDTO
    {
        public int UserId { get; set; }
        public NotificationType NotificationType { get; set; }
        public int ModUser { get; set; }
    }
    #endregion

    #region Notify Approver Model
    public class NotifyApprover
    {
         public int TimesheetID { get; set; }
        public int UserID { get; set; }
        public string UserName { get; set; }
        public string tsDuration { get; set; }
        public DateTime SubmittedOn { get; set; }

        public string? SubmissionComment { get; set; }
        public int DaysDue { get; set; }
        public int ManagerId { get; set; }
        public string ManagerName { get; set; }
        public string Email { get; set; }
        
    }
    #endregion

    #region Weekly Email Reminder to fill TS
    public class WeeklyTSReminder
    {
        public string? UserName { get; set; }
        public string? UserEmail { get; set; }
        public string? ManagerEmail { get; set; }
        public List<TSReminderDetails> TSDetails { get; set; }
    }

    public class TSReminderDetails
    {
        public string? TsDuration { get; set; }
        public string? Status { get; set; }
        public DateTime StartDate { get; set; }
    }
    #endregion

    #region Leave Workflow

    #region Leave Submission Email
    public class LeaveSubmissionEmailDTO
    {
        public int RequestID { get; set; }
        public int? LogID { get; set; }
        public string ThreadMessageId { get; set; }
        public string ApplicantEmail { get; set; }
        public string ApplicantName { get; set; }
        public string ApplicantDept { get; set; }
        public string ApproverMail { get; set; }
        public string ApproverName { get; set; }
        public string LeaveType { get; set; }
        public DateTime LeaveStartDate { get; set; }
        public DateTime LeaveEndDate { get; set; }
        public decimal TotalDays { get; set; }
        public string Reason { get; set; }
        public DateTime AppliedOn { get; set; }
    }
    #endregion

    #region Manager Response Email
    public class ManagerResponseEmailDTO
    {
        public string Response { get; set; }
        public string Comment { get; set; }
        public string ApplicantName { get; set; }
        public DateTime RespondedOn { get; set; }

    }
    #endregion

    #region HR Response Email
    #endregion

    #region Leave Cancellation Email
    #endregion

    #region ENUMs
    public enum LeaveEmailType
    {
        InitialSubmission,
        ManagerResponse,
        HRResponse,
        CancelRequest
    }

    public enum LeaveStatus
    {
        Pending,
        ManagerApproved,
        ManagerRejected,
        HRApproved,
        HRRejected
    }
    #endregion

    #region Leave Email Context
    public class LeaveEmailContextDTO
    {
        public int LogID { get; set; }
        public int RequestID { get; set; }
        public string ThreadMessageId { get; set; }
        public int ApplicantID { get; set; }
        public string ApplicantEmail { get; set; }
        public string ApplicantName { get; set; }
        public int ApplicantLocn { get; set; }
        public int ApplicantDeptID { get; set; }
        public string ApplicantDept { get; set; }
        public string ApproverEmail { get; set; }
        public string ApproverName { get; set; }
        public DateTime AppliedOn { get; set; }
        public LeaveStatus CurrentStatus { get; set; }
        public string LeaveType { get; set; }
        public DateTime LeaveStartDate { get; set; }
        public DateTime LeaveEndDate { get; set; }
        public decimal TotalDays { get; set; }
        public string Reason { get; set; }
        public int HRID { get; set; }
        public string HRName { get; set; }

        public List<DayDetailsDTO> LeaveDayDetails { get; set; }
        
    }
    public class DayDetailsDTO
    {
        //Leave Day Details fields
        public int? LeaveDayDetailID { get; set; }
        public DateTime? LeaveDate { get; set; }
        public string DayType { get; set; }
        public DateTime? DayCreatedOn { get; set; }
        public DateTime? DayModifiedOn { get; set; }
    }
    #endregion

    #endregion

    public class NotifyApproverPost
    {
        public int TimesheetID { get; set; }
        public int UserID { get; set; }
        public int ManagerId { get; set; }
    }

        #region Get user notification
        public class GetNotificationDTO
    {
        public int RecordId { get; set; }
        public int UserId { get; set; }
        public int NotificationId { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Icon { get; set; }
        public bool IsRead { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedOn { get; set; }
    }


    #endregion

}