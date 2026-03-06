using Microsoft.AspNetCore.Mvc;
using UCITMS.Data.IRepositories;
using UCITMS.Models;
using UCITMS.Common;
using System.Data;

namespace UCITMS.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LeaveController : Controller
    {
        #region Variables and DI

        private ILeaveRepository _leaveRepository;
        private readonly INotificationRepository _notificationRepository;
        private readonly IHelperRepository _helperRepoistory;

        public LeaveController(ILeaveRepository leaveRepository, INotificationRepository notificationRepository, IHelperRepository helperRepository)
        {
            _leaveRepository = leaveRepository;
            _notificationRepository = notificationRepository;
            _helperRepoistory = helperRepository;
        }

        #endregion

        ////////////////

        #region Leave Types

        [AppAuthorizationFilter(AutherizationType.Menu, Item.Leave_Management)]
        [HttpGet("GetLeaveTypes")]
        public async Task<IActionResult> GetLeaveTypes()
        {
            List<GetAllLeaveTypesDTO> leavetypes = await _leaveRepository.GetLeaveTypesAsync();
            return Ok(leavetypes);
        }

        [AppAuthorizationFilter(AutherizationType.Menu, Item.Leave_Management)]
        [HttpPost("SaveLeaveType")]
        public async Task<IActionResult> SaveLeaveType(POSTLeaveTypeDTO leaveType)
        {
            leaveType.ModUser = UserSession.GetUserId(HttpContext);
            string result = await _leaveRepository.AddOrUpdateLeaveTypeAsync(leaveType);
            return Ok(result);
        }

        #endregion

        #region Leave Policies

        [AppAuthorizationFilter(AutherizationType.Menu, Item.Leave_Management)]
        [HttpGet("GetLeavePolicies")]
        public async Task<IActionResult> GetLeavePolicies()
        {
            List<GetAllLeavePoiciesDTO> policyDetails = await _leaveRepository.GetLeavePoliciesAsync();
            return Ok(policyDetails);
        }

        [AppAuthorizationFilter(AutherizationType.Menu, Item.Leave_Management)]
        [HttpPost("SaveLeavePolicy")]
        public async Task<IActionResult> SaveLeavePolicy(PostLeavePolicyDTO leavePolicy)
        {
            string result = await _leaveRepository.SaveLeavePolicyAsync(leavePolicy);
            return Ok(result);
        }

        #endregion

        #region User-Leave Summary

        [AppAuthorizationFilter(AutherizationType.Menu, Item.Leave_Management)]
        [HttpGet("GetUserLeaveSummary")]
        public async Task<IActionResult> GetUserLeaveSummary()
        {
            List<GetUserLeaveSummaryDTO> summary = await _leaveRepository.GetUserLeaveSummaryAsync();
            return Ok(summary);
        }

        #endregion

        #region User - Policy Mapping

        #region GET
        [AppAuthorizationFilter(AutherizationType.Menu, Item.Leave_Management)]
        [HttpGet("GetUserPolicyMapping")]
        public async Task<IActionResult> GetUserPolicyMapping()
        {
            List<GETUserPolicyMappingDTO> userPolicyInfo = await _leaveRepository.GetUserPolicyMappingAsync();
            return Ok(userPolicyInfo);
        }

        #region Get User Leave Summary Details

        [HttpGet("GetUserLeaveSummaryDetails")]
        public async Task<IActionResult> GetUserLeaveSummaryDetails(int? userId)
        {
            if (userId == null)
            {
                userId = UserSession.GetUserId(HttpContext);
            }

            if (userId == null)
                return Unauthorized("User session expired or UserId not provided.");

            var summary = await _leaveRepository.GetUserLeaveSummaryDetailsAsync(userId.Value);

            if (summary == null || summary.Count == 0)
                return NotFound("No policy assigned or no leave data found.");

            return Ok(summary);
        }

        #endregion

        #endregion

        #region POST
        [AppAuthorizationFilter(AutherizationType.Menu, Item.Leave_Management)]
        [HttpPost("SaveUserPolicyMapping")]
        public async Task<IActionResult> SaveUserPolicyMapping(POSTUserPolicyMappingDTO obj)
        {
            obj.ModUser = (int)UserSession.GetUserId(HttpContext);
            string result = await _leaveRepository.SaveUserPolicyMappingAsync(obj);
            return Ok(result);
        }
        #endregion

        #endregion

        #region Add User - Policy Mapping
        #region Users Dropdown List
        [AppAuthorizationFilter(AutherizationType.Menu, Item.Leave_Management)]
        [HttpGet("GetAllUsersWithoutPolicy")]
        public async Task<IActionResult> GetAllUsersWithoutPolicy()
        {
            List<GETUsersWithoutPolicy> allUsersWithoutPolicies = await _leaveRepository.GetAllUsersWithoutPolicy();
            return Ok(allUsersWithoutPolicies);
        }
        #endregion

        #region Policy type Dropdown List
        [AppAuthorizationFilter(AutherizationType.Menu, Item.Leave_Management)]
        [HttpGet("GetAllActiveLeavePolicies")]
        public async Task<IActionResult> GetAllActiveLeavePolicies()
        {
            List<GETLeavePolicyddl> allActiveLeavePolices = await _leaveRepository.GetAllActiveLeavePolicies();
            return Ok(allActiveLeavePolices);
        }
        #endregion
        #endregion

        #region Insert/Update Leave Request

        [AppAuthorizationFilter(AutherizationType.Menu, Item.Employee_Dashboard)]
        [HttpPost("InsertOrUpdateLeaveRequest")]
        public async Task<IActionResult> InsertOrUpdateLeaveRequest(LeaveRequestModel model)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            int? userId = UserSession.GetUserId(HttpContext);
            if (userId == null)
                return Unauthorized("User session expired or not found.");

            model.UserID = userId.Value;
            model.ModUserId = userId.Value;

            model.Reason = _helperRepoistory.DecodeStripAndTrimHTML(model.Reason);

            ValidationDTO result = await _leaveRepository.InsertOrUpdateLeaveRequestAsync(model);

            if (result.Status > 0)
            {
                _notificationRepository.SendLeaveEmail(result.Status, LeaveEmailType.InitialSubmission);
            }

            return Ok(result);

        }

        #endregion

        #region Leave Dropdown
        [AppAuthorizationFilter(AutherizationType.Menu, Item.Employee_Dashboard)]
        [HttpGet("GetUserRemainingLeaves")]
        public async Task<IActionResult> GetLeavesDropdown(int? UserId)
        {
            if(UserId == null)
            {
                UserId = UserSession.GetUserId(HttpContext);
            }
            var leaveTypes = await _leaveRepository.GetUserRemainingLeaves(UserId);
            return Ok(new { result = leaveTypes });
        }


        #endregion

        #region Leave Request Approval

        #region Get All Leave Request Approval Workflows

        [AppAuthorizationFilter(AutherizationType.Menu, Item.Employee_Dashboard)]
        [HttpGet("GetAllLRApprovalWorkflows")]
        public async Task<IActionResult> GetLeaveApprovals()
        {
            int? userId = UserSession.GetUserId(HttpContext);
            if (userId == null)
                return Unauthorized("User session expired or not found.");

            var leaveApprovals = await _leaveRepository.GetAllLeaveApprovalsAsync(userId.Value);
            return Ok(leaveApprovals);
        }

        #endregion

        #region Manager Response

        [AppAuthorizationFilter(AutherizationType.Menu, Item.Pending_Approval)]
        [HttpPost("ProcessManagerAction")]
        public async Task<IActionResult> ProcessManagerAction(ManagerActionDTO managerAction)
        {
            managerAction.ModUser = UserSession.GetUserId(HttpContext);
            ValidationDTO result = await _leaveRepository.ProcessManagerActionAsync(managerAction);

            _notificationRepository.SendLeaveEmail(managerAction.RequestID, LeaveEmailType.ManagerResponse, managerAction);

            return Ok(result);
        }

        #endregion

        #region HR Response

        [AppAuthorizationFilter(AutherizationType.Menu, Item.Leave_Management)]
        [HttpPost("ProcessHRAction")]
        public async Task<IActionResult> ProcessHRAction(ManagerActionDTO hrAction)
        {
            hrAction.ModUser = UserSession.GetUserId(HttpContext);
            ValidationDTO result = await _leaveRepository.ProcessHRActionAsync(hrAction);

            _notificationRepository.SendLeaveEmail(hrAction.RequestID, LeaveEmailType.HRResponse, hrAction);

            return Ok(result);
        }

        #endregion

        #region Cancel Leave Request

        [AppAuthorizationFilter(AutherizationType.Menu, Item.Employee_Dashboard)]
        [HttpPost("CancelLeaveRequest")]
        public async Task<IActionResult> CancelLeaveRequest(CancelLeaveApprovalDTO cancelRequest)
        {
            cancelRequest.ModUser = UserSession.GetUserId(HttpContext);
            ValidationDTO result = await _leaveRepository.CancelLeaveApprovalAsync(cancelRequest);

            if(result.Status != -1)
            {
                _notificationRepository.SendLeaveEmail(cancelRequest.RequestID, LeaveEmailType.CancelRequest);
            }
            return Ok(result);
        }

        #endregion

        #endregion

        #region Show pending manager response
        [HttpPost("manager-approvals")]
        public async Task<IActionResult> GetManagerApprovals(int? moduser)
        {
            moduser = UserSession.GetUserId(HttpContext);
            List<GetManagerApprovalRequestDTO> result = await _leaveRepository.GetManagerApprovalAsync(moduser);
            return Ok(result);
        }
        #endregion

        #region Get LeaveTypes by Policy for respective user

        [HttpGet("GetLeaveTypesByPolicy")]
        public async Task<IActionResult> GetLeaveTypesByPolicy()
        {
            int userId = (int)UserSession.GetUserId(HttpContext); 

            var leaveTypes = await _leaveRepository.GetLeaveTypesByPolicyAsync(userId);

            if (leaveTypes == null || !leaveTypes.Any())
            {
                return Ok(new
                {
                    success = false,
                    message = "No Leaves Available. Contact HR and check Policy.",
                    data = new List<object>() // Always return list format
                });
            }

            return Ok(new
            {
                success = true,
                data = leaveTypes
            });
        }

        #endregion

        #region Show pending hr response
        [HttpPost("hr-approvals")]
        public async Task<IActionResult> GetHRApprovals(int? moduser)
        {
            moduser = UserSession.GetUserId(HttpContext);
            List<HRApprovalRequest> result = await _leaveRepository.GetHRApprovalAsync(moduser);
            return Ok(result);
        }
        #endregion
    }
}
