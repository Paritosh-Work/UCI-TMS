using System.Globalization;

namespace UCITMS.Models
{
    #region Leave Types
    public class GetAllLeaveTypesDTO
    {
        public int LeaveTypeId { get; set; }
        public string LeaveName { get; set; }
        public string Description { get; set; }
        public string ColorCode { get; set; }
        public bool IsActive { get; set; }
        public string CreatedBy { get; set; }
        public string ModifiedBy { get; set; }
    }

    public class POSTLeaveTypeDTO
    {
        public int LeaveTypeId { get; set; }
        public string LeaveName { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
        public string ColorCode { get; set; }
        public int? ModUser { get; set; }
    }

    #endregion

    #region Leave Policies

    #region GET
    public class GetAllLeavePoiciesDTO
    {
        public int PolicyID { get; set; }
        public string PolicyName { get; set; }
        public int LeaveTypeID { get; set; }
        public string LeaveName { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
        public int? AnnualAllowance { get; set; }
        public int? MonthlyLimit { get; set; }
        public bool CarryForwardAllowed { get; set; }
        public bool RequiresApproval { get; set; }
        public string CreatedBy { get; set; }
        public DateTime CreatedOn { get; set; }
        public string ModifiedBy { get; set; }
        public DateTime ModifiedOn { get; set; }
    }
    #endregion

    #region POST
    public class PostLeavePolicyDTO
    {
        public int PolicyID { get; set; }
        public string PolicyName { get; set; }
        public List<int> LeaveTypeID { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
        public int? AnnualAllowance { get; set; }
        public int? MonthlyLimit { get; set; }
        public bool CarryForwardAllowed { get; set; }
        public bool RequiresApproval { get; set; }
        public int ModUser { get; set; }
    }
    #endregion

    #endregion

    #region User Leave Summary

    #region GET
    public class GetUserLeaveSummaryDTO
    {
        public string UserName { get; set; }
        public string PolicyName { get; set; }
        public string LeaveTypeName { get; set; }
        public int Year { get; set; }
        public int? AnnualAlowance { get; set; }
        public int? MonthlyLimit { get; set; }
        public decimal UsedLeaves { get; set; }
        public decimal RemainingLeaves { get; set; }
        public int CarriedLeaves { get; set; }
        public DateTime CarriedLeavesExpiry { get; set; }
    }
    #endregion

    #region GET
    public class GetUserLeaveSummaryDetailsDTO
    {
        public string? PolicyName { get; set; }
        public string? LeaveTypeName { get; set; }
        public int? MaxAllotedPerYear { get; set; }
        public decimal? RemainingLeaves { get; set; }
        public decimal? UsedLeaves { get; set; }
        public DateTime? CarryForwardExpiry { get; set; }
    }
    #endregion


    #endregion

    #region User - Policy Mapping

    #region GET
    public class GETUserPolicyMappingDTO
    {
        public int UserID { get; set; }
        public string UserName { get; set; }
        public int PolicyID { get; set; }
        public string PolicyName { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string ModifiedBy { get; set; }
        public DateTime ModifiedOn { get; set; }
    }
    #endregion

    #region POST
    public class POSTUserPolicyMappingDTO
    {
        public int UserID { get; set; }
        public int PolicyID { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int? ModUser { get; set; }
    }
    #endregion

    #endregion

    #region Add User - Policy Mapping

    #region GET
    public class GETUsersWithoutPolicy
    {
        public int UserID { get; set; }
        public string UserName { get; set; }

    }

    public class GETLeavePolicyddl
    {
        public int PolicyID { get; set; }
        public string PolicyName { get; set; }
        public string Description { get; set; }
    }
    #endregion

    #endregion

    #region Create Leave Request

    #region Leave Dropdown
    public class GetUserRemainingLeavesDTO
    {
        public int? LeaveTypeId { get; set; }
        public string? LeaveName { get; set; }
        public decimal? RemainingLeaves { get; set; }
    }

    #endregion

    #region Leave Day Details
    public class LeaveDayDetailDTO
    {
        public DateTime LeaveDate { get; set; }
        public string DayType { get; set; } 
    }
    #endregion

    #region POST
    public class LeaveRequestModel
    {
        public int? RequestID { get; set; }
        public int? UserID { get; set; }
        public int LeaveTypeID { get; set; }
        public DateTime LeaveStartDate { get; set; }
        public DateTime LeaveEndDate { get; set; }
        public string Reason { get; set; }
        public string? Comments { get; set; }
        public int? CancelledByUserID { get; set; }
        public DateTime? CancelledOn { get; set; }
        public string? CancelReason { get; set; }
        public int ModUserId { get; set; }
        public List<LeaveDayDetailDTO> LeaveDayDetails { get; set; } = new();
    }

    #endregion

    #endregion
    

    #region Leave Request Approval

    #region Get All Leave Request Approval Workflows

    public class GetAllLeaveApprovalsDTO
    {
        public string? StatusName { get; set; }
        public DateTime LeaveStartDate { get; set; }
        public DateTime LeaveEndDate { get; set; }
        public string? HRName {  get; set; }
        public string? ManagerName { get; set; }
        public string? Reason { get; set; }
        public int LRApprovalID { get; set; }
        public int RequestID { get; set; }
        public int UserID { get; set; }
        public int? ManagerID { get; set; }
        public string? ManagerResponse { get; set; }
        public DateTime? ManagerResponseOn { get; set; }
        public string? ManagerComment { get; set; }
        public int? HRID { get; set; }
        public string? HRResponse { get; set; }
        public DateTime? HRResponseOn { get; set; }
        public string? HRComment { get; set; }
        public bool IsCancelled { get; set; }
        public int CreatedBy { get; set; }
        public DateTime CreatedOn { get; set; }
        public int ModifiedBy { get; set; }
        public DateTime ModifiedOn { get; set; }
        public int LeaveTypeID { get; set; }
        public string? LeaveName { get; set; }
        public string? CreatedByName { get; set; }
        public List<LeaveDayDetailDTO> LeaveDayDetails { get; set; }
    }

    #endregion

    #region Post Manager Response

    public class ManagerActionDTO
    {
        public int RequestID { get; set; }
        public string? Response { get; set; } 
        public string? Comment { get; set; }
        public int? ModUser { get; set; }
    }

    #endregion

    #region Get Show Leave Request to manager

    public class GetManagerApprovalRequestDTO
    {
        public int? Status { get; set; }
        public int? ModUser { get; set; }
        public int RequestID { get; set; }
        public int UserID { get; set; }
        public string? RequestedBy { get; set; }
        public int LeaveTypeID { get; set; }
        public string? LeaveName { get; set; }
        public DateTime? RequestDate { get; set; }
        public DateTime? LeaveStartDate { get; set; }
        public DateTime? LeaveEndDate { get; set; }
        public DateTime? ManagerResponseOn {get; set;}
        public decimal TotalDays { get; set; }
        public string? Reason { get; set; }
        public string? Comments { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? CreatedOn { get; set; }
        public string? ModifiedBy { get; set; }
        public DateTime? ModifiedOn { get; set; }

        public string ManagerName { get; set; }
        public List<LeaveDayDetailDTO> LeaveDayDetails { get; set; }
    }

    #endregion

    #region HR Response

    public class HRActionDTO
    {
        public int RequestID { get; set; }
        public string Response { get; set; } 
        public string Comment { get; set; }
        public int? ModUser { get; set; }
    }

    #endregion

    #region Show Leave Request to HR

    public class HRApprovalRequest
    {
        public int? ModUser { get; set; }
        public int RequestID { get; set; }
        public int UserID { get; set; }
        public string? RequestedBy { get; set; }
        public int LeaveTypeID { get; set; }
        public string? LeaveName { get; set; }
        public DateTime? RequestDate { get; set; }
        public DateTime? ManagerResponseOn { get; set; }

        public int ManagerResponse { get; set; }
        public string ManagerName { get; set; }

        public string HRName { get; set; }

        public DateTime? HRResponseOn { get; set; }
        public int HRResponse { get; set; }
        public string? HRComment { get; set; }
        public DateTime? LeaveStartDate { get; set; }
        public DateTime? LeaveEndDate { get; set; }
        public decimal TotalDays { get; set; }

        public int Status { get; set; }
        public string? Reason { get; set; }
        public string? Comment { get; set; }  //manager comment
        public string? CreatedBy { get; set; }
        public DateTime? CreatedOn { get; set; }
        public string? ModifiedBy { get; set; }
        public DateTime? ModifiedOn { get; set; }
        public List<LeaveDayDetailDTO> LeaveDayDetails { get; set; }
    }

    #endregion

    #region Cancel Leave Request

    public class CancelLeaveApprovalDTO
    {
        public int RequestID { get; set; }
        public int? ModUser { get; set; }
    }

    #endregion

    #region Get LeaveTypes by Policy for respective user
    public class LeaveTypeByPolicyDTO
    {
        public int? UserID { get; set; }
        public int? LeaveTypeID { get; set; }
        public string? LeaveName { get; set; }
        public decimal? LeaveCount { get; set; }
        public int? MaxAllotedPerYear { get; set; }
        public int? MaxAllotedPerMonth { get; set; }

    }

    #endregion

    #endregion




}
