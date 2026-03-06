using System.Data;
using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using UCITMS.Data.IRepositories;
using UCITMS.Models;
using System.Text.Json;


namespace UCITMS.Data.Repositories
{
    public class LeaveRepository : ILeaveRepository
    {
        #region Variables and DI
        private string _connectionString;
        private IConfiguration _configuration;
        private readonly INotificationRepository _notificationRepository;

        public LeaveRepository(IConfiguration configuration, INotificationRepository notificationRepository)
        {
            _configuration = configuration;
            _connectionString = _configuration.GetConnectionString("connectionString");
            _notificationRepository = notificationRepository;
        }
        #endregion

        //InsertOrUpdateLeaveRequest

        #region Leave Types

        #region GET
        public async Task<List<GetAllLeaveTypesDTO>> GetLeaveTypesAsync()
        {
            List<GetAllLeaveTypesDTO> leavetypes = new List<GetAllLeaveTypesDTO>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.GetAllLeaveTypes", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                await conn.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (reader.Read())
                    {
                        leavetypes.Add(new GetAllLeaveTypesDTO
                        {
                            LeaveTypeId = reader.GetInt32(reader.GetOrdinal("LeaveTypeID")),
                            LeaveName = reader.GetString(reader.GetOrdinal("LeaveName")),
                            Description = reader.GetString(reader.GetOrdinal("Description")),
                            ColorCode = reader.GetString(reader.GetOrdinal("ColorCode")),
                            IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                            CreatedBy = reader.GetString(reader.GetOrdinal("CreatedBy")),
                            ModifiedBy = reader.IsDBNull(reader.GetOrdinal("ModifiedBy")) ? "--" : reader.GetString(reader.GetOrdinal("ModifiedBy"))
                        });
                    }
                }
            }

            return leavetypes;
        }
        #endregion

        #region POST
        public async Task<string> AddOrUpdateLeaveTypeAsync(POSTLeaveTypeDTO leavetype)
        {
            string result = "";

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.AddOrUpdateLeaveType", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                cmd.Parameters.AddWithValue("@LeaveTypeId", leavetype.LeaveTypeId);
                cmd.Parameters.AddWithValue("@LeaveName", leavetype.LeaveName);
                cmd.Parameters.AddWithValue("@Description", leavetype?.Description);
                cmd.Parameters.AddWithValue("@IsActive", leavetype?.IsActive);
                cmd.Parameters.AddWithValue("@Color", leavetype?.ColorCode);
                cmd.Parameters.AddWithValue("@ModUser", leavetype?.ModUser);

                await conn.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result = reader["Message"].ToString();
                    }
                }

                if (string.IsNullOrEmpty(result))
                {
                    result = "Some Error Occured while saving Leave Type Data";
                }
            }
            return result;
        }
        #endregion

        #endregion

        #region Leave Policies

        #region GET
        public async Task<List<GetAllLeavePoiciesDTO>> GetLeavePoliciesAsync()
        {
            List<GetAllLeavePoiciesDTO> leavePolicies = new List<GetAllLeavePoiciesDTO>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.GetAllLeavePolicies", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                await conn.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (reader.Read())
                    {
                        leavePolicies.Add(new GetAllLeavePoiciesDTO
                        {
                            PolicyID = reader.GetInt32(reader.GetOrdinal("PolicyID")),
                            PolicyName = reader.GetString(reader.GetOrdinal("PolicyName")),
                            LeaveTypeID = reader.GetInt32(reader.GetOrdinal("LeaveTypeID")),
                            LeaveName = reader.GetString(reader.GetOrdinal("LeaveName")),
                            Description = reader.GetString(reader.GetOrdinal("Description")),
                            IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                            AnnualAllowance = reader.IsDBNull(reader.GetOrdinal("AnnualAllowance")) ? null : reader.GetInt32(reader.GetOrdinal("AnnualAllowance")),
                            MonthlyLimit = reader.IsDBNull(reader.GetOrdinal("MonthlyLimit")) ? null : reader.GetInt32(reader.GetOrdinal("MonthlyLimit")),
                            CarryForwardAllowed = reader.GetBoolean(reader.GetOrdinal("CarryForwardAllowed")),
                            RequiresApproval = reader.GetBoolean(reader.GetOrdinal("RequiresApproval")),
                            CreatedBy = reader.GetString(reader.GetOrdinal("CreatedBy")),
                            CreatedOn = reader.GetDateTime(reader.GetOrdinal("CreatedOn")),
                            ModifiedBy = reader.IsDBNull(reader.GetOrdinal("ModifiedBy")) ? "--" : reader.GetString(reader.GetOrdinal("ModifiedBy")),
                            ModifiedOn = reader.IsDBNull(reader.GetOrdinal("ModifiedOn")) ? new DateTime(1000, 1, 1) : reader.GetDateTime(reader.GetOrdinal("ModifiedOn"))
                        });
                    }
                }
            }

            return leavePolicies;
        }
        #endregion

        #region POST
        public async Task<string> SaveLeavePolicyAsync(PostLeavePolicyDTO leavePolicy)
        {
            string result = "";

            using(SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.AddOrUpdateLeavePolicyInfo", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };
                
                cmd.Parameters.AddWithValue("PolicyID", leavePolicy.PolicyID);
                cmd.Parameters.AddWithValue("PolicyName", leavePolicy.PolicyName);
                cmd.Parameters.AddWithValue("LeaveTypeID", leavePolicy.LeaveTypeID);
                cmd.Parameters.AddWithValue("Desription", leavePolicy.Description);
                cmd.Parameters.AddWithValue("IsActive", leavePolicy.IsActive);
                cmd.Parameters.AddWithValue("AnnualAllowance", leavePolicy.AnnualAllowance);
                cmd.Parameters.AddWithValue("MonthlyLimit", leavePolicy.MonthlyLimit);
                cmd.Parameters.AddWithValue("CarryForwardAllowed", leavePolicy.CarryForwardAllowed);
                cmd.Parameters.AddWithValue("RequiresApproval", leavePolicy.RequiresApproval);
                cmd.Parameters.AddWithValue("ModUser", leavePolicy.ModUser);

                await conn.OpenAsync();

                using(SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (reader.Read())
                    {
                        result = reader["Message"].ToString();
                    }

                    if(string.IsNullOrEmpty(result))
                    {
                        result = "Some Error Occured while saving Leave Policy";
                    }
                }
            }

            return result;
        }
        #endregion

        #endregion

        #region User - Leave Summary

        #region GET
        public async Task<List<GetUserLeaveSummaryDTO>> GetUserLeaveSummaryAsync()
        {
            List<GetUserLeaveSummaryDTO> summary = new List<GetUserLeaveSummaryDTO>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.GetUserLeaveSummary", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                await conn.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (reader.Read())
                    {
                        summary.Add(new GetUserLeaveSummaryDTO
                        {
                            UserName = reader.GetString(reader.GetOrdinal("DisplayName")),
                            PolicyName = reader.GetString(reader.GetOrdinal("PolicyName")),
                            LeaveTypeName = reader.GetString(reader.GetOrdinal("LeaveName")),
                            //Year = reader.GetInt32(reader.GetOrdinal("Year")),
                            Year = reader.IsDBNull(reader.GetOrdinal("Year")) ? 0 : reader.GetInt32(reader.GetOrdinal("Year")),
                            AnnualAlowance = reader.IsDBNull(reader.GetOrdinal("AnnualAllowance")) ? null : reader.GetInt32(reader.GetOrdinal("AnnualAllowance")),
                            MonthlyLimit = reader.IsDBNull(reader.GetOrdinal("MonthlyLimit")) ? null : reader.GetInt32(reader.GetOrdinal("MonthlyLimit")),
                            UsedLeaves = reader.IsDBNull(reader.GetOrdinal("UsedLeaves")) ? 0m : reader.GetDecimal(reader.GetOrdinal("UsedLeaves")),
                            RemainingLeaves = reader.IsDBNull(reader.GetOrdinal("RemainingLeaves")) ? 0m : reader.GetDecimal(reader.GetOrdinal("RemainingLeaves")),
                            //CarriedLeaves = reader.GetInt32(reader.GetOrdinal("CarryForwardLeaves")),
                            CarriedLeaves = reader.IsDBNull(reader.GetOrdinal("CarryForwardLeaves")) ? 0 : reader.GetInt32(reader.GetOrdinal("CarryForwardLeaves")),                            CarriedLeavesExpiry = reader.IsDBNull(reader.GetOrdinal("CarryForwardExpiry")) ? new DateTime(1000, 1, 1) : reader.GetDateTime(reader.GetOrdinal("CarryForwardExpiry"))
                        });
                    }
                }
            }

            return summary;
        }
        #endregion

        #endregion

        #region User - Policy Mapping

        #region GET

        public async Task<List<GETUserPolicyMappingDTO>> GetUserPolicyMappingAsync()
        {
            List<GETUserPolicyMappingDTO> userPolicyInfo = new List<GETUserPolicyMappingDTO>();

            using(SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.GetUserLeavePolicyMapping", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                await conn.OpenAsync();

                using(SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (reader.Read())
                    {
                        userPolicyInfo.Add(new GETUserPolicyMappingDTO
                        {
                            UserID = reader.GetInt32(reader.GetOrdinal("UserID")),
                            UserName = reader.GetString(reader.GetOrdinal("DisplayName")),
                            PolicyID = reader.GetInt32(reader.GetOrdinal("PolicyID")),
                            PolicyName = reader.GetString(reader.GetOrdinal("PolicyName")),
                            StartDate = reader.GetDateTime(reader.GetOrdinal("StartDate")),
                            EndDate = reader.GetDateTime(reader.GetOrdinal("EndDate")),
                            ModifiedBy = reader.GetString(reader.GetOrdinal("ModifiedBy")),
                            ModifiedOn = reader.GetDateTime(reader.GetOrdinal("ModifiedOn"))
                        });
                    }
                }
            }
            return userPolicyInfo;
        }

        public async Task<List<GetUserLeaveSummaryDetailsDTO>> GetUserLeaveSummaryDetailsAsync(int modUserId)
        {
            List<GetUserLeaveSummaryDetailsDTO> leaveSummaryList = new List<GetUserLeaveSummaryDetailsDTO>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("[dbo].[GetUserLeaveSummaryDetails]", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                cmd.Parameters.AddWithValue("@ModUser", modUserId);
                await conn.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        // Skip result if it's a message like "No policy assigned"
                        if (reader.FieldCount == 1 && reader.GetName(0) == "Message") continue;

                        leaveSummaryList.Add(new GetUserLeaveSummaryDetailsDTO
                        {
                            PolicyName = reader["PolicyName"]?.ToString(),
                            LeaveTypeName = reader["LeaveName"]?.ToString(),
                            MaxAllotedPerYear = reader.IsDBNull(reader.GetOrdinal("MaxAllotedPerYear")) ? 0 : reader.GetInt32(reader.GetOrdinal("MaxAllotedPerYear")),
                            RemainingLeaves = reader.IsDBNull(reader.GetOrdinal("RemainingLeaves")) ? 0 : reader.GetDecimal(reader.GetOrdinal("RemainingLeaves")),
                            UsedLeaves = reader.IsDBNull(reader.GetOrdinal("UsedLeaves")) ? 0 : reader.GetDecimal(reader.GetOrdinal("UsedLeaves")),
                            CarryForwardExpiry = reader.IsDBNull(reader.GetOrdinal("CarryForwardExpiry")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("CarryForwardExpiry"))
                        });
                    }
                }
            }

            return leaveSummaryList;
        }

        #endregion

        #region POST
        public async Task<string> SaveUserPolicyMappingAsync(POSTUserPolicyMappingDTO obj)
        {
            string result = "";

            using(SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.AddOrUpdateUserLeavePolicy", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                cmd.Parameters.AddWithValue("@UserID", obj.UserID);
                cmd.Parameters.AddWithValue("@PolicyID", obj.PolicyID);
                cmd.Parameters.AddWithValue("@StartDate", obj.StartDate);
                cmd.Parameters.AddWithValue("@EndDate", obj.EndDate);
                cmd.Parameters.AddWithValue("@ModUser", obj.ModUser);

                await conn.OpenAsync();

                using(SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        result = reader["Message"].ToString();
                    }

                    if(string.IsNullOrEmpty(result))
                    {
                        result = "Error Occured while Saving User-Policy Mapping";
                    }
                }
            }

            return result;

        }
        #endregion

        #endregion

        #region Add User Policy Mapping
        public async Task<List<GETUsersWithoutPolicy>> GetAllUsersWithoutPolicy()
        {
            List<GETUsersWithoutPolicy> userWithoutPolicyInfo = new List<GETUsersWithoutPolicy>();
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.GetUsersWithoutPolicy", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                await conn.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (reader.Read())
                    {
                        userWithoutPolicyInfo.Add(new GETUsersWithoutPolicy
                        {
                            UserID = reader.GetInt32(reader.GetOrdinal("UserID")),
                            UserName = reader.GetString(reader.GetOrdinal("DisplayName"))
                        });
                    }
                }
            }
            return userWithoutPolicyInfo;
        }

        public async Task<List<GETLeavePolicyddl>> GetAllActiveLeavePolicies()
        {
            List<GETLeavePolicyddl> activeLeavePolicy = new List<GETLeavePolicyddl>();
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.GetAllActiveLeavePolicy", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                await conn.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (reader.Read())
                    {
                        activeLeavePolicy.Add(new GETLeavePolicyddl
                        {
                            PolicyID = reader.GetInt32(reader.GetOrdinal("PolicyID")),
                            PolicyName = reader.GetString(reader.GetOrdinal("PolicyName")),
                            Description = reader.GetString(reader.GetOrdinal("Description"))
                        });
                    }
                }
            }
            return activeLeavePolicy;
        }
        #endregion

        #region Create Leave Request

        public async Task<List<GetUserRemainingLeavesDTO>> GetUserRemainingLeaves(int? UserId)
        {
            List<GetUserRemainingLeavesDTO> leavetypes = new List<GetUserRemainingLeavesDTO>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("[dbo].[GetUserRemainingLeaves]", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                cmd.Parameters.AddWithValue("@ModUserId", UserId);
                await conn.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        leavetypes.Add(new GetUserRemainingLeavesDTO
                        {
                            LeaveTypeId = reader.IsDBNull(reader.GetOrdinal("LeaveTypeID")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("LeaveTypeID")),
                            LeaveName = reader.IsDBNull(reader.GetOrdinal("LeaveName")) ? null : reader.GetString(reader.GetOrdinal("LeaveName")),
                            RemainingLeaves = reader.IsDBNull(reader.GetOrdinal("RemainingLeaves")) ? (decimal?)null : reader.GetDecimal(reader.GetOrdinal("RemainingLeaves"))

                        });
                    }
                }
            }

            return leavetypes;
        }




        public async Task<ValidationDTO> InsertOrUpdateLeaveRequestAsync(LeaveRequestModel model)
        {
            ValidationDTO result = new ValidationDTO();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("dbo.AddOrUpdateLeaveRequest", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@RequestID", model.RequestID ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@UserID", model.UserID ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@LeaveTypeID", model.LeaveTypeID);
                    cmd.Parameters.AddWithValue("@LeaveStartDate", model.LeaveStartDate);
                    cmd.Parameters.AddWithValue("@LeaveEndDate", model.LeaveEndDate);
                    cmd.Parameters.AddWithValue("@Reason", model.Reason ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@Comments", model.Comments ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@CancelledByUserID", model.CancelledByUserID ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@CancelledOn", model.CancelledOn ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@CancelReason", model.CancelReason ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@ModUserId", model.ModUserId);

                    // Table-valued parameter
                    DataTable leaveDayTable = new DataTable();
                    leaveDayTable.Columns.Add("LeaveDate", typeof(DateTime));
                    leaveDayTable.Columns.Add("DayType", typeof(string));

                    foreach (var detail in model.LeaveDayDetails)
                    {
                        leaveDayTable.Rows.Add(detail.LeaveDate, detail.DayType);
                    }

                    SqlParameter tvpParam = cmd.Parameters.AddWithValue("@LeaveDayDetails", leaveDayTable);
                    tvpParam.SqlDbType = SqlDbType.Structured;
                    tvpParam.TypeName = "dbo.LeaveDayDetailType";

                    await conn.OpenAsync();

                    using(SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        while(reader.Read())
                        {
                            result.Status = Convert.ToInt32(reader["Status"]);
                            result.Message = reader["Message"].ToString();
                        }

                        if(result == null)
                            {
                            result.Status = -2;
                            result.Message = "Some Error occured while Submiting Leave Request";
                        }
                    }
                }
            }

            return result;
        }

        #endregion

        #region Leave Request Approval

        #region Get All Leave Request Approval Workflows

        public async Task<List<GetAllLeaveApprovalsDTO>> GetAllLeaveApprovalsAsync(int userId)
        {
            List<GetAllLeaveApprovalsDTO> leaveApprovals = new List<GetAllLeaveApprovalsDTO>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.GetAllLRApprovalWorkflows_v1", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };
                cmd.Parameters.AddWithValue("@UserID", userId);

                await conn.OpenAsync();
                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var dto = new GetAllLeaveApprovalsDTO
                        {
                            StatusName = reader.GetString(reader.GetOrdinal("StatusName")),
                            LeaveStartDate = reader.GetDateTime(reader.GetOrdinal("LeaveStartDate")),
                            LeaveEndDate = reader.GetDateTime(reader.GetOrdinal("LeaveEndDate")),
                            HRName = !reader.IsDBNull(reader.GetOrdinal("HRName")) ? reader.GetString(reader.GetOrdinal("HRName")) : null,
                            ManagerName = !reader.IsDBNull(reader.GetOrdinal("ManagerName")) ? reader.GetString(reader.GetOrdinal("ManagerName")) : null,
                            Reason = !reader.IsDBNull(reader.GetOrdinal("Reason")) ? reader.GetString(reader.GetOrdinal("Reason")) : null,
                            LRApprovalID = reader.GetInt32(reader.GetOrdinal("LRApprovalID")),
                            RequestID = reader.GetInt32(reader.GetOrdinal("RequestID")),
                            UserID = reader.GetInt32(reader.GetOrdinal("UserID")),
                            ManagerID = !reader.IsDBNull(reader.GetOrdinal("ManagerID")) ? reader.GetInt32(reader.GetOrdinal("ManagerID")) : (int?)null,
                            ManagerResponse = !reader.IsDBNull(reader.GetOrdinal("ManagerResponse")) ? reader.GetString(reader.GetOrdinal("ManagerResponse")) : null,
                            ManagerComment = !reader.IsDBNull(reader.GetOrdinal("ManagerComment")) ? reader.GetString(reader.GetOrdinal("ManagerComment")) : null,
                            HRID = !reader.IsDBNull(reader.GetOrdinal("HRID")) ? reader.GetInt32(reader.GetOrdinal("HRID")) : (int?)null,
                            HRResponse = !reader.IsDBNull(reader.GetOrdinal("HRResponse")) ? reader.GetString(reader.GetOrdinal("HRResponse")) : null,
                            HRComment = !reader.IsDBNull(reader.GetOrdinal("HRComment")) ? reader.GetString(reader.GetOrdinal("HRComment")) : null,
                            IsCancelled = reader.GetBoolean(reader.GetOrdinal("IsCancelled")),
                            CreatedBy = reader.GetInt32(reader.GetOrdinal("CreatedBy")),
                            CreatedOn = reader.GetDateTime(reader.GetOrdinal("CreatedOn")),
                            ModifiedBy = reader.GetInt32(reader.GetOrdinal("ModifiedBy")),
                            ModifiedOn = reader.GetDateTime(reader.GetOrdinal("ModifiedOn")),
                            LeaveTypeID = reader.GetInt32(reader.GetOrdinal("LeaveTypeID")),
                            LeaveName = reader.GetString(reader.GetOrdinal("LeaveName")),
                            ManagerResponseOn = reader.IsDBNull(reader.GetOrdinal("ManagerResponseOn"))
                                                    ? (DateTime?)null
                                                    : reader.GetDateTime(reader.GetOrdinal("ManagerResponseOn")),

                            HRResponseOn = reader.IsDBNull(reader.GetOrdinal("HRResponseOn"))
                                                    ? (DateTime?)null
                                                    : reader.GetDateTime(reader.GetOrdinal("HRResponseOn")),

                        };

                        // Handle JSON parsing for LeaveDayDetails
                        if (!reader.IsDBNull(reader.GetOrdinal("LeaveDayDetails")))
                        {
                            var json = reader.GetString(reader.GetOrdinal("LeaveDayDetails"));
                            dto.LeaveDayDetails = JsonSerializer.Deserialize<List<LeaveDayDetailDTO>>(json,
                                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        }
                        else
                        {
                            dto.LeaveDayDetails = new List<LeaveDayDetailDTO>();
                        }

                        leaveApprovals.Add(dto);
                    }
                }
            }

            return leaveApprovals;
        }

    #endregion

        #region Manager Response

        public async Task<ValidationDTO> ProcessManagerActionAsync(ManagerActionDTO managerAction)
        {
            ValidationDTO result = new ValidationDTO();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.UpdateManagerResponse_v2", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                cmd.Parameters.AddWithValue("@RequestID", managerAction.RequestID);
                cmd.Parameters.AddWithValue("@Response", managerAction.Response);
                cmd.Parameters.AddWithValue("@Comment", string.IsNullOrEmpty(managerAction.Comment) ? DBNull.Value : (object)managerAction.Comment);
                cmd.Parameters.AddWithValue("@ModUser", managerAction.ModUser);

                await conn.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Status = Convert.ToInt32(reader["Status"]);
                        result.Message= reader["Message"].ToString();
                    }
                }

                if (result == null)
                {
                    result.Status = -2;
                    result.Message = "Some Error Occurred while processing Manager Action";
                }
            }
            return result;
        }

        #endregion

        #region HR Response

        public async Task<ValidationDTO> ProcessHRActionAsync(ManagerActionDTO hrAction)
        {
            ValidationDTO result = new ValidationDTO();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.UpdateHRResponse", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                cmd.Parameters.AddWithValue("@RequestID", hrAction.RequestID);
                cmd.Parameters.AddWithValue("@Response", hrAction.Response);
                cmd.Parameters.AddWithValue("@Comment", string.IsNullOrEmpty(hrAction.Comment) ? DBNull.Value : (object)hrAction.Comment);
                cmd.Parameters.AddWithValue("@ModUser", hrAction.ModUser);

                await conn.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Status = Convert.ToInt32(reader["Status"]);
                        result.Message = reader["Message"].ToString();
                    }
                }

                if (result == null)
                {
                    result.Status = -2;
                    result.Message = "Some Error Occurred while processing HR Action";
                }
            }
            return result;
        }

        #endregion

        #region Cancel Leave Request

        public async Task<ValidationDTO> CancelLeaveApprovalAsync(CancelLeaveApprovalDTO cancelRequest)
        {
            ValidationDTO result = new ValidationDTO();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.CancelLeaveRequest", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                cmd.Parameters.AddWithValue("@RequestID", cancelRequest.RequestID);
                cmd.Parameters.AddWithValue("@ModUser", cancelRequest.ModUser);

                await conn.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Status = Convert.ToInt32(reader["Status"]);
                        result.Message = reader["Message"].ToString();
                    }
                }

                if (string.IsNullOrEmpty(result.Message))
                {
                    result.Status = -1;
                    result.Message = "Some Error Occurred while cancelling Leave Approval";
                }
            }
            return result;
        }

        #endregion

        #endregion

        #region Show pending manager response

        public async Task<List<GetManagerApprovalRequestDTO>> GetManagerApprovalAsync(int? moduser)
        {
            List<GetManagerApprovalRequestDTO> approvals = new List<GetManagerApprovalRequestDTO>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.GetManagerPendingApproval_v1", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                // Use properties from the request model
                cmd.Parameters.AddWithValue("@ManagerID", moduser ?? (object)DBNull.Value);

                await conn.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        List<LeaveDayDetailDTO> leaveDayDetails;

                        if (!reader.IsDBNull(reader.GetOrdinal("LeaveDayDetails")))
                        {
                            var json = reader.GetString(reader.GetOrdinal("LeaveDayDetails"));
                            leaveDayDetails = JsonSerializer.Deserialize<List<LeaveDayDetailDTO>>(json,
                                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        }
                        else
                        {
                            leaveDayDetails = new List<LeaveDayDetailDTO>();
                        }

                        approvals.Add(new GetManagerApprovalRequestDTO
                        {
                            RequestID = Convert.ToInt32(reader["RequestID"]),
                            UserID = Convert.ToInt32(reader["UserID"]),
                            Status = Convert.ToInt32(reader["Status"]),
                            RequestedBy = reader["RequestedBy"].ToString(),
                            LeaveTypeID = Convert.ToInt32(reader["LeaveTypeID"]),
                            LeaveName = reader["LeaveName"].ToString(),
                            //RequestDate = Convert.ToDateTime(reader["RequestDate"]),
                            // LeaveStartDate = Convert.ToDateTime(reader["LeaveStartDate"]),
                            // LeaveEndDate = Convert.ToDateTime(reader["LeaveEndDate"]),
                            RequestDate = reader["RequestDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["RequestDate"]),
                            LeaveStartDate = reader["LeaveStartDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["LeaveStartDate"]),
                            LeaveEndDate = reader["LeaveEndDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["LeaveEndDate"]),
                            TotalDays = Convert.ToDecimal(reader["TotalDays"]),
                            Reason = reader["Reason"].ToString(),
                            Comments = reader["ManagerComment"].ToString(),
                            CreatedBy = reader["CreatedBy"].ToString(),
                            // CreatedOn = Convert.ToDateTime(reader["CreatedOn"]),
                            CreatedOn = reader["CreatedOn"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["CreatedOn"]),
                            ModifiedBy = reader["ModifiedBy"].ToString(),
                            ManagerName = reader["ManagerName"] == DBNull.Value ? null : reader["ManagerName"].ToString(),
                            ManagerResponseOn = reader["ManagerResponseOn"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["ManagerResponseOn"]),
                           ModifiedOn = reader["ModifiedOn"] == DBNull.Value ? null : (DateTime?)Convert.ToDateTime(reader["ModifiedOn"]),
                            ModUser = moduser,
                            LeaveDayDetails = leaveDayDetails
                        });
                    }
                }
            }

            return approvals;
        }

        #endregion

        #region Show pending hr response

        public async Task<List<HRApprovalRequest>> GetHRApprovalAsync(int? moduser)
        {
            List<HRApprovalRequest> approvals = new List<HRApprovalRequest>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.GetHRApproval_v1", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                cmd.Parameters.AddWithValue("@HRID", moduser ?? (object)DBNull.Value);

                await conn.OpenAsync();

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        List<LeaveDayDetailDTO> leaveDayDetails;

                        if (!reader.IsDBNull(reader.GetOrdinal("LeaveDayDetails")))
                        {
                            var json = reader.GetString(reader.GetOrdinal("LeaveDayDetails"));
                            leaveDayDetails = JsonSerializer.Deserialize<List<LeaveDayDetailDTO>>(json,
                                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        }
                        else
                        {
                            leaveDayDetails = new List<LeaveDayDetailDTO>();
                        }

                        approvals.Add(new HRApprovalRequest
                        {
                            RequestID = Convert.ToInt32(reader["RequestID"]),
                            UserID = Convert.ToInt32(reader["UserID"]),
                            RequestedBy = reader["RequestedBy"].ToString(),
                            LeaveTypeID = Convert.ToInt32(reader["LeaveTypeID"]),
                            LeaveName = reader["LeaveName"].ToString(),
                            RequestDate = reader["RequestDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["RequestDate"]),
                            Status = Convert.ToInt32(reader["Status"]),
                            LeaveStartDate = reader["LeaveStartDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["LeaveStartDate"]),
                            LeaveEndDate = reader["LeaveEndDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["LeaveEndDate"]),
                            TotalDays = Convert.ToDecimal(reader["TotalDays"]),
                            Reason = reader["Reason"].ToString(),
                            Comment = reader["ManagerComment"].ToString(),
                            CreatedBy = reader["CreatedBy"].ToString(),
                            CreatedOn = reader["CreatedOn"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["CreatedOn"]),
                            ModifiedBy = reader["ModifiedBy"].ToString(),
                            ModifiedOn = reader["ModifiedOn"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["ModifiedOn"]),
                            ManagerResponse = Convert.ToInt32(reader["ManagerResponse"]),
                            ManagerResponseOn = reader["ManagerResponseOn"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["ManagerResponseOn"]),
                            ManagerName = reader["ManagerName"] == DBNull.Value ? null : reader["ManagerName"].ToString(),
                            HRName = reader["HRName"] == DBNull.Value ? null : reader["HRName"].ToString(),
                            HRResponse = Convert.ToInt32(reader["HRResponse"]),
                            HRResponseOn = reader["HRResponseOn"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["HRResponseOn"]),
                            HRComment = reader["HRComment"].ToString(),
                            ModUser = moduser,
                            LeaveDayDetails = leaveDayDetails
                        });
                    }
                }
            }

            return approvals;
        }

        #endregion

        #region Get LeaveTypes by Policy for respective user
        public async Task<IEnumerable<LeaveTypeByPolicyDTO>> GetLeaveTypesByPolicyAsync(int userId)
        {
            var leaveTypes = new List<LeaveTypeByPolicyDTO>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("dbo.GetLeaveTypesByPolicy", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@UserID", userId);

                    await conn.OpenAsync();
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            leaveTypes.Add(new LeaveTypeByPolicyDTO
                            {
                                UserID = reader.IsDBNull(reader.GetOrdinal("UserID")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("UserID")),
                                LeaveTypeID = reader.IsDBNull(1) ? (int?)null : reader.GetInt32(1),
                                LeaveName = reader.IsDBNull(2) ? null : reader.GetString(2),
                                LeaveCount = reader.IsDBNull(3) ? null : (decimal)reader.GetDecimal(3),
                                MaxAllotedPerYear = reader.IsDBNull(4) ? (int?)null : reader.GetInt32(4),
                                MaxAllotedPerMonth = reader.IsDBNull(5) ? (int?)null : reader.GetInt32(5)
                            });
                        }
                    }
                }
            }

            return leaveTypes;
        }

        #endregion
    }
}
