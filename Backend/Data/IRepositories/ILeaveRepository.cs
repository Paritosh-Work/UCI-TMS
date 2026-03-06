using UCITMS.Models;

namespace UCITMS.Data.IRepositories
{
    public interface ILeaveRepository
    {
        # region Leave Types
        
        Task<List<GetAllLeaveTypesDTO>> GetLeaveTypesAsync();
        
        Task<string> AddOrUpdateLeaveTypeAsync(POSTLeaveTypeDTO leavetype);

        #endregion

        #region Leave Policies
        
        Task<List<GetAllLeavePoiciesDTO>> GetLeavePoliciesAsync();

        Task<string> SaveLeavePolicyAsync(PostLeavePolicyDTO obj);

        #endregion

        #region User-Leave Summary
        
        Task<List<GetUserLeaveSummaryDTO>> GetUserLeaveSummaryAsync();

        Task<List<GetUserLeaveSummaryDetailsDTO>> GetUserLeaveSummaryDetailsAsync(int modUserId);

        #endregion

        #region User - Policy Mapping

        Task<List<GETUserPolicyMappingDTO>> GetUserPolicyMappingAsync();
        
        Task<string> SaveUserPolicyMappingAsync(POSTUserPolicyMappingDTO obj);

        #endregion

        #region Add User Leave Policy
        Task<List<GETUsersWithoutPolicy>> GetAllUsersWithoutPolicy();
        Task<List<GETLeavePolicyddl>> GetAllActiveLeavePolicies();
        #endregion

        #region Create Leave Request

        Task<List<GetUserRemainingLeavesDTO>> GetUserRemainingLeaves(int? UserId);

        Task<ValidationDTO> InsertOrUpdateLeaveRequestAsync(LeaveRequestModel model);
        #endregion

        #region Leave Request Approval

        Task<List<GetAllLeaveApprovalsDTO>> GetAllLeaveApprovalsAsync(int userId);
        Task<ValidationDTO> ProcessManagerActionAsync(ManagerActionDTO managerAction);
        Task<ValidationDTO> ProcessHRActionAsync(ManagerActionDTO hrAction);
        Task<ValidationDTO> CancelLeaveApprovalAsync(CancelLeaveApprovalDTO cancelRequest);

        #endregion

        #region Show pending manager respone

        Task<List<GetManagerApprovalRequestDTO>> GetManagerApprovalAsync(int? moduser);

        #endregion

        #region Get LeaveTypes by Policy for respective user

        Task<IEnumerable<LeaveTypeByPolicyDTO>> GetLeaveTypesByPolicyAsync(int userId);

        #endregion

        #region Show pending hr respone

        Task<List<HRApprovalRequest>> GetHRApprovalAsync(int? moduser);

        #endregion
    }
}
