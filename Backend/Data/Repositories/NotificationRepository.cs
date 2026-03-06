using Azure.Core;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.Data;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using UCITMS;
using UCITMS.Common;
using UCITMS.Data.IRepositories;
using UCITMS.Models;
using UCITMS.ViewModels;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace UCITMS.Data.Repositories
{
    public class NotificationRepository : INotificationRepository
    {
        #region Variables and Constructors

        private string _connectionString;
        private IConfiguration _configuration;
        private IAppConfigRepository _AppConfig;
        private bool _isFeedback = false;
        private FeedbackDTO feedback = new FeedbackDTO();
        private bool _isLeave = false;
        private LeaveEmailContextDTO _leaveEmailObj = new LeaveEmailContextDTO();

        public NotificationRepository(IConfiguration configuration, IAppConfigRepository _appConfig)
        {
            _configuration = configuration;
            _AppConfig = _appConfig;
            _connectionString = _configuration.GetConnectionString("connectionString");
        }
        #endregion

        #region Send Approval Emails
        public Task SendApprovalEmails()
        {

            List<ApprovalEmailItem> approvers = GetApprvers();
            foreach (ApprovalEmailItem _approver in approvers)
            {
                NotificationDTO _objMail = GetNotificationData(_approver);
                if (_objMail != null)
                {
                    SendMail(_objMail);
                    foreach (TimeSheetItems _item in _approver.TimesheetItems)
                    {
                        UpdateSentStatus(_item);
                    }
                }
            }
            return Task.CompletedTask;
        }
        #endregion

        #region Mark Notification as Sent
        public void UpdateSentStatus(TimeSheetItems _item)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.UpdateNotificationSentStatus", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@WorkFlowId", _item.WorkflowId);
                conn.Open();
                cmd.ExecuteNonQuery();
            }

        }
        #endregion

        #region Create Email Object for Each Manager
        private NotificationDTO GetNotificationData(ApprovalEmailItem item)
        {
            NotificationDTO objEmail = new NotificationDTO();
            objEmail.EmailCategory = "Manager Email for Approval";
            objEmail.to = item.Primaryapprover.Email;
            objEmail.subject = _AppConfig.GetValue(Common.ConfigType.APPROVAL_EMAIL_SUBJECT);
            objEmail.body = CreateEmailBody(item);
            return objEmail;

        }
        #endregion

        #region Get List of All Managers
        public List<ApprovalEmailItem> GetApprvers()
        {
            List<ApprovalEmailItem> items = new List<ApprovalEmailItem>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.GetapproverForNotification", conn);
                cmd.CommandType = CommandType.StoredProcedure;

                conn.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        ApprovalEmailItem _item = new ApprovalEmailItem();
                        _item.Primaryapprover = new approver();
                        _item.Primaryapprover.UserId = reader.GetInt32(reader.GetOrdinal("ManagerID"));
                        _item.Primaryapprover.Name = reader.GetString(reader.GetOrdinal("ManagerName"));
                        _item.Primaryapprover.Email = reader.GetString(reader.GetOrdinal("ManagerEmail"));
                        GetTimesheetForApproval(_item);
                        items.Add(_item);
                    }
                }
            }

            return items;

        }
        #endregion

        #region All Pending Timesheets under the manager
        public void GetTimesheetForApproval(ApprovalEmailItem _item)
        {
            _item.TimesheetItems = new List<TimeSheetItems>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.GetTimesheetsForEmailNotifications", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@ManagerID", _item.Primaryapprover.UserId);
                conn.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        TimeSheetItems _TimeSheetItem = new TimeSheetItems();
                        _TimeSheetItem.TimesheetID = reader.GetInt32(reader.GetOrdinal("TimesheetID"));
                        _TimeSheetItem.WorkflowId = reader.GetInt32(reader.GetOrdinal("WorkflowId"));
                        _TimeSheetItem.EmployeeName = reader.GetString(reader.GetOrdinal("EmployeeName"));
                        _TimeSheetItem.DisplayTitle = reader.GetString(reader.GetOrdinal("DisplayTitle"));
                        _TimeSheetItem.Hours = reader.GetInt32(reader.GetOrdinal("HoursTotal"));
                        _TimeSheetItem.SubmissionComment = reader.IsDBNull("SubmissionComment") ? null : reader.GetString("SubmissionComment");
                        _TimeSheetItem.SubmittedOn = reader.GetDateTime(reader.GetOrdinal("SubmittedOn"));
                        _item.TimesheetItems.Add(_TimeSheetItem);
                    }
                }
            }

        }
        #endregion

        #region Main Method to Create Email Body 
        private string CreateEmailBody(ApprovalEmailItem objItem)
        {
            // Fetch the main email body template
            string EmailBody = _AppConfig.GetTemplate(Common.TemplateType.Approval_Email_Body);

            EmailBody = EmailBody.Replace("{{UserName}}", objItem.Primaryapprover.Name);
            EmailBody = EmailBody.Replace("{{LinkURL}}", _AppConfig.GetValue(Common.ConfigType.CURRENT_SITE_BASE_URL) + "?redirect=PendingApprovals");

            #region Generate Email Table
            StringBuilder trData = new StringBuilder();
            int RowCounter = 0;

            foreach (TimeSheetItems _i in objItem.TimesheetItems)
            {
                RowCounter++;

                trData.AppendLine($@"
                <tr>
                    <td>{RowCounter}</td>
                    <td>{_i.EmployeeName}</td>
                    <td>{_i.DisplayTitle}</td> <!-- Assuming DisplayTitle is Duration -->
                    <td>{_i.SubmittedOn}</td>
                </tr>");

                // Only add the comment row if there is a SubmissionComment
                if (!string.IsNullOrEmpty(_i.SubmissionComment))
                {
                    trData.AppendLine($@"
                    <tr>
                        <td colspan=""4"">
                            <div class=""comment-label"">Comment from {_i.EmployeeName}:</div>
                            <div class=""submission-comment"">
                                ""{_i.SubmissionComment}""
                            </div>
                        </td>
                    </tr>");
                }
            }
            #endregion

            EmailBody = EmailBody.Replace("{{TableRows}}", trData.ToString());

            return EmailBody;
        }

        #endregion

        #region Send Email Methods on Timesheet Rejection

        #region Main Method To Send Reject Email 
        public void SendTimesheetRejectEmail(int TimesheetId)
        {
            NotificationDTO _objMail = new NotificationDTO();
            RejectEmail objData = CreateRejectEmailObject(TimesheetId);
            _objMail.EmailCategory = "Timesheet Rejection Email";
            _objMail.to = objData.EmployeeEmail;
            _objMail.subject = _AppConfig.GetValue(Common.ConfigType.TIMESHEET_REJECT_EMAIL_SUBJECT);
            _objMail.subject = _objMail.subject.Replace("{{TimesheetDuration}}", objData.TimesheetDuration);
            _objMail.body = CreateRejectEmailBody(objData);
            SendMail(_objMail);



        }
        #endregion

        #region Create Email body using Template from Database
        private string CreateRejectEmailBody(RejectEmail objEmail)
        {
            string EmailBody = _AppConfig.GetTemplate(Common.TemplateType.Employee_Email_On_Timesheet_Rejection);
            EmailBody = EmailBody.Replace("{{UserName}}", objEmail.EmployeeName);
            EmailBody = EmailBody.Replace("{{TSDuration}}", objEmail.TimesheetDuration);
            EmailBody = EmailBody.Replace("{{ManagerName}}", objEmail.ManagerName);
            EmailBody = EmailBody.Replace("{{RejectionComments}}", objEmail.RejectionComment);
            return EmailBody;
        }
        #endregion

        #region Create Reject Email Object using Stored Proc
        private RejectEmail CreateRejectEmailObject(int TimesheetId)
        {

            RejectEmail objEmail = new RejectEmail();
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.GetRejectEmailContent", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@TimesheetId", TimesheetId);
                conn.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        objEmail.RejectionComment = reader.IsDBNull(reader.GetOrdinal("RejectionComment")) ? null : reader.GetString(reader.GetOrdinal("RejectionComment"));
                        objEmail.EmployeeName = reader.GetString(reader.GetOrdinal("EmployeeName"));
                        objEmail.EmployeeEmail = reader.GetString(reader.GetOrdinal("EmployeeEmail"));
                        objEmail.ManagerName = reader.GetString(reader.GetOrdinal("ManagerName"));
                        objEmail.TimesheetDuration = reader.GetString(reader.GetOrdinal("TimesheetDuration"));

                    }
                }
            }



            return objEmail;
        }
        #endregion

        #endregion

        #region Emails for Feedback
        public Task SendFeedbackEmail(FeedbackDTO fbobj)
        {
            feedback = fbobj;
            string EmailBody = _AppConfig.GetTemplate(Common.TemplateType.FeedBack_Email_Body);

            EmailBody = EmailBody.Replace("{{Name}}", fbobj.Name);
            EmailBody = EmailBody.Replace("{{Title}}", fbobj.Title);
            EmailBody = EmailBody.Replace("{{Description}}", fbobj.Description);
            EmailBody = EmailBody.Replace("{{RequestType}}", fbobj.RequestType);

            EmailBody = EmailBody.Replace("{{RequestDate}}", fbobj.RequestDate?.ToString("MM-dd-yyyy") ?? "N/A");
            EmailBody = EmailBody.Replace("{{EndDate}}", fbobj.EndDate?.ToString("MM-dd-yyyy") ?? "N/A");

            EmailBody = EmailBody.Replace("{{Priority}}", fbobj.Priority);

            _isFeedback = true;

            NotificationDTO objFbMail = new NotificationDTO();
            objFbMail.EmailCategory = "Feedback Email for Support Team";
            objFbMail.to = _AppConfig.GetValue(ConfigType.SUPPORT_EMAILS_LIST);
            objFbMail.subject = _AppConfig.GetValue(ConfigType.SUPPORT_EMAILS_SUBJECT);
            objFbMail.body = EmailBody;

            SendMail(objFbMail);

            return Task.CompletedTask;
        }

        #endregion

        #region Global Send Email Helper Method
        public void SendMail(NotificationDTO objEmail)
        {

            #region Load SMTP Config Value from DataBase
            string SMTPServer = _AppConfig.GetValue(ConfigType.SMTP_SERVER);
            int SMTPPort = int.Parse(_AppConfig.GetValue(ConfigType.SMTP_PORT));
            string SystemEmail = _AppConfig.GetValue(ConfigType.SMTP_USER);
            string SystemPassword = _AppConfig.GetValue(ConfigType.SMTP_USER_PWD_ENCRYPTED);
            bool EnableSsl = bool.Parse(_AppConfig.GetValue(ConfigType.EnableSsl));
            bool ForceRedirect = bool.Parse(_AppConfig.GetValue(ConfigType.ForceRedirect));
            //reversing the string (VERY WEAK CONFIG)
            SystemPassword = new string(SystemPassword.ToCharArray().Reverse().ToArray());
            #endregion

            #region Set Up SMTP Client
            var smtpClient = new SmtpClient(SMTPServer)
            {
                Port = SMTPPort,
                Credentials = new NetworkCredential(SystemEmail, SystemPassword),
                EnableSsl = EnableSsl,
            };
            #endregion

            #region Create Message Object
            MailMessage message = new MailMessage();
            //message.From = new MailAddress(objEmail.from);

            string threadMessageId = null;

            if(_isLeave)
            {
                if(!string.IsNullOrEmpty(_leaveEmailObj.ThreadMessageId))
                {
                    message.Headers.Add("In-Reply-To", _leaveEmailObj.ThreadMessageId);
                    message.Headers.Add("References", _leaveEmailObj.ThreadMessageId);
                }
                else
                {
                    threadMessageId = $"<{Guid.NewGuid()}@uciny.com>";
                    _leaveEmailObj.ThreadMessageId = threadMessageId;
                    message.Headers.Add("Message-ID", threadMessageId);
                }
            }

            message.Subject = objEmail.subject;

            message.Body = objEmail.body;
            message.Priority = MailPriority.Normal;
            message.IsBodyHtml = true;
            MailAddress from;
            if(_isFeedback)
            {
                from = new MailAddress(SystemEmail, feedback.Name);
            }
            else if(_isLeave)
            {
                from = new MailAddress(SystemEmail, _leaveEmailObj.ApplicantName);
            }
            else
            {
                from = new MailAddress(SystemEmail, _AppConfig.GetValue(Common.ConfigType.SENDER_NAME));
            }
            message.From = from;
            #endregion

            #region Add To
            //to fields can be sepearted by comma or semicolon
            objEmail.to = objEmail.to.Replace(",", ";");
            foreach (string email in objEmail.to.Split(';'))
            {
                message.To.Add(email);
            }
            #endregion

            #region Add CC
            //fields can be sepearted by comma or semicolon
            if (!string.IsNullOrEmpty(objEmail.cc))
            {
                objEmail.cc = objEmail.cc.Replace(",", ";");
                foreach (string email in objEmail.cc.Split(';'))
                {
                    message.CC.Add(email);
                }
            }
            #endregion

            #region Add BCC 
            objEmail.bcc = _AppConfig.GetValue(ConfigType.SYSTEM_BCC_EMAILS);
            if (!string.IsNullOrEmpty(objEmail.bcc))
            {
                objEmail.bcc = objEmail.bcc.Replace(",", ";");
                foreach (string email in objEmail.bcc.Split(';'))
                {
                    message.Bcc.Add(email);
                }
            }
            #endregion


            #region If Force Redirect is Enabled 
            if (ForceRedirect)
            {
                message.Subject = $"** FORCED REDIRECTED EMAIL *** {message.Subject}";
                message.Body = $"<FONT COLOR=RED><U>THIS IS FORCED REDIRECTED EMAIL, DISABLE THIS SETTING FROM CONFIGURATION AFTER TESTING IS COMPLETE</U></FONT><HR>{message.Body}";
                message.To.Clear();

                //Here we are adding BCC list into To Field
                if (!string.IsNullOrEmpty(objEmail.bcc))
                {
                    objEmail.bcc = objEmail.bcc.Replace(",", ";");
                    foreach (string email in objEmail.bcc.Split(';'))
                    {
                        message.To.Add(email);
                    }
                }
                else
                {
                    message.To.Add("ritesh@uciny.com");
                }


                message.Bcc.Clear();

            }

            #endregion


            smtpClient.Send(message);
            
            SaveEmailLog(objEmail, from.Address, _isLeave ? (_leaveEmailObj.ThreadMessageId ?? threadMessageId)  : null);

            if(_isFeedback)
            {
                SaveFeedbackLog(feedback);
            }

            if(_isLeave)
            {
                SaveLeaveEmailLog();
            }
        }
        #region Save Email Log
        public void SaveEmailLog(NotificationDTO objEmail,string EmailFrom, string threadMessageId = null)
        {

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.SaveEmailLogs", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Category", objEmail.EmailCategory);
                cmd.Parameters.AddWithValue("@SentTo", objEmail.to);
                cmd.Parameters.AddWithValue("@SentFrom", EmailFrom);
                cmd.Parameters.AddWithValue("@Subject", objEmail.subject);
                cmd.Parameters.AddWithValue("@EmailBody", objEmail.body);
                cmd.Parameters.AddWithValue("@CC", objEmail.cc != null ? objEmail.cc : "");
                cmd.Parameters.AddWithValue("@BCC", objEmail.bcc != null ? objEmail.bcc : "");
                cmd.Parameters.AddWithValue("@ThreadMessageId", (object)threadMessageId ?? DBNull.Value);

                conn.Open();
                
                using(SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        feedback.LogId = _leaveEmailObj.LogID = reader.GetInt32(0);
                        _leaveEmailObj.LogID = reader.GetInt32(0);
                    }
                }
            }

        }
        #endregion

        #region Save Feedback Email Log
        public void SaveFeedbackLog(FeedbackDTO feedback)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.SaveFeedbackEmailLog", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("LogId", feedback.LogId ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("RequestDate", feedback.RequestDate ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("EndDate", feedback.EndDate ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("Name", feedback.Name);
                cmd.Parameters.AddWithValue("SenderEmail", feedback.SenderEmail);
                cmd.Parameters.AddWithValue("Title", feedback.Title);
                cmd.Parameters.AddWithValue("Description", feedback.Description ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("RequestType", feedback.RequestType);
                cmd.Parameters.AddWithValue("Priority", feedback.Priority ?? (object)DBNull.Value);
                conn.Open();
                cmd.ExecuteNonQuery();
                _isFeedback = false;
            }
        }
        #endregion

        #region Save Leave Email Log
        public void SaveLeaveEmailLog()
        {
            using(SqlConnection conn = new SqlConnection(_connectionString))
            {
                Console.WriteLine(_leaveEmailObj.ThreadMessageId);
                SqlCommand cmd = new SqlCommand("dbo.SaveLeaveEmailLog", conn);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.AddWithValue("@LogID", _leaveEmailObj.LogID);
                cmd.Parameters.AddWithValue("@RequestID", _leaveEmailObj.RequestID);
                cmd.Parameters.AddWithValue("@SentFrom", _leaveEmailObj.ApplicantEmail);
                cmd.Parameters.AddWithValue("@ThreadMessageID", _leaveEmailObj.ThreadMessageId);

                conn.Open();
                cmd.ExecuteNonQuery();
                _isLeave = false;
            }
        }
        #endregion

        #endregion

        #region Bell Icon notification Region
        #region Capture Notification
        public void CaptureNotification(CaptureNotificationDTO objNotification)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("CaptureNotification", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@UserId", objNotification.UserId);
                    cmd.Parameters.AddWithValue("@NotificationId", (int)objNotification.NotificationType);
                    cmd.Parameters.AddWithValue("@ModUser", objNotification.ModUser);

                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
        }

        #endregion

        #region Get Notification count
        public int GetNotificationCount(int userId)
        {
            int notificationCount = 0;

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("dbo.GetNotificationCount", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@UserId", userId);

                    notificationCount = (int)cmd.ExecuteScalar();
                }
            }

            return notificationCount;
        }
        #endregion

        #region Get Notifications for User
        public async Task<List<GetNotificationDTO>> GetNotificationsAsync(int userId)
        {
            var notifications = new List<GetNotificationDTO>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                await conn.OpenAsync();
                using (SqlCommand cmd = new SqlCommand("dbo.GetUserNotifications", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@UserId", userId);

                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            notifications.Add(new GetNotificationDTO
                            {
                                RecordId = reader.GetInt32(reader.GetOrdinal("RecordId")),
                                UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                                NotificationId = reader.GetInt32(reader.GetOrdinal("NotificationId")),
                                Title = reader.GetString(reader.GetOrdinal("Title")),
                                Description = reader.GetString(reader.GetOrdinal("Description")),
                                Icon = reader.GetString(reader.GetOrdinal("Icon")),
                                IsRead = reader.GetBoolean(reader.GetOrdinal("IsRead")),
                                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                                CreatedOn = reader.GetDateTime(reader.GetOrdinal("CreatedOn"))
                            });
                        }
                    }
                }
            }

            return notifications;
        }

        #endregion

        #region Mark notification as inactive
        public async Task<bool> MarkNotificationAsInactiveAsync(int recordId, int modUser)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                await conn.OpenAsync();
                using (SqlCommand cmd = new SqlCommand("MarkNotificationInactive", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@RecordId", recordId);
                    cmd.Parameters.AddWithValue("@ModUser", modUser);

                    var rowsAffected = await cmd.ExecuteScalarAsync();

                    return (int)rowsAffected > 0;
                }
            }
        }
        #endregion

        #region Mark notification as Read
        public async Task<bool> MarkNotificationsAsReadAsync(int userId)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                await conn.OpenAsync();
                using (SqlCommand cmd = new SqlCommand("MarkNotificationsAsRead", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@UserId", userId);

                    var rowsAffected = await cmd.ExecuteScalarAsync();

                    return (int)rowsAffected > 0;
                }
            }
        }
        #endregion
        #endregion

        #region Reminder Email Methods

        #region Create TS Reminder Object
        public List<WeeklyTSReminder> CreateTSReminderObjectAsync(int? userid)
        {
            List<WeeklyTSReminder> reminders = new List<WeeklyTSReminder>();

            using(SqlConnection conn = new SqlConnection(_connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("dbo.GetWeeklyTSReminderDetails", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@UserID", userid ?? (object)DBNull.Value);

                    conn.Open();

                    using(SqlDataReader reader = cmd.ExecuteReader())
                    {
                        Dictionary<string, WeeklyTSReminder> reminderDict = new Dictionary<string, WeeklyTSReminder>();

                        while (reader.Read())
                        {
                            string? username = reader["UserName"].ToString();
                            string? duration = reader["TsDuration"].ToString();
                            string? useremail = reader["UserEmail"].ToString();
                            string? manageremail = reader["ManagerEmail"].ToString();
                            string? status = reader["Status"].ToString();
                            DateTime startdate = Convert.ToDateTime(reader["StartDate"]);

                            if (!reminderDict.ContainsKey(username))
                            {
                                reminderDict[username] = new WeeklyTSReminder
                                {
                                    UserName = username,
                                    UserEmail = useremail,
                                    //ManagerEmail = manageremail,
                                    TSDetails = new List<TSReminderDetails>()
                                };
                            }

                            reminderDict[username].TSDetails.Add(new TSReminderDetails{
                                TsDuration = duration,
                                Status = status,
                                StartDate = startdate,
                            });
                        }

                        reminders.AddRange(reminderDict.Values);
                    }
                }
            }

            return reminders;
        }
        #endregion

        #region SendTsReminderEmail
        public bool SendTSReminderEmail(int? userID)
        {
            List<WeeklyTSReminder> reminderList = CreateTSReminderObjectAsync(userID);
            List<NotificationDTO> emails = new List<NotificationDTO>();

            foreach (WeeklyTSReminder item in reminderList)
            {

                if (string.IsNullOrEmpty(item.UserEmail))
                    continue;

                NotificationDTO _objMail = new NotificationDTO();
                _objMail.EmailCategory = "Weekly reminder for Peding Timesheets";
                _objMail.to = item.UserEmail;
                _objMail.cc = item.ManagerEmail; 
                _objMail.subject = _AppConfig.GetValue(Common.ConfigType.SUBJECT_OF_TS_REMINDER_EMAILS);

                string emailBody = _AppConfig.GetTemplate(Common.TemplateType.Weekly_TSReminder_Email_Template);
                
                emailBody = emailBody.Replace("{{UserName}}", item.UserName);
                StringBuilder rows = new StringBuilder();
                foreach (var tsd in item.TSDetails)
                {
                    string statusClass = tsd.Status.ToLower() switch
                    {
                        "rejected" => "status-label status-rejected",
                        "draft" => "status-label status-draft",
                        "pending" => "status-label status-pending",
                        _ => "status-label status-pending" // Default to pending styling if unknown
                    };

                    rows.AppendLine($@"
                    <tr>
                        <td>{tsd.TsDuration}</td>
                        <td><span class=""{statusClass}"">{tsd.Status}</span></td>
                    </tr>");
                }
                emailBody = emailBody.Replace("{{TSDetails}}", rows.ToString());
                _objMail.body = emailBody;

                emails.Add(_objMail);
                SendMail(_objMail);
            }
            return true;

        }
        #endregion

        #endregion

        #region Leave Email Methods

        #region Send Leave Email
        public bool SendLeaveEmail(int reqID, LeaveEmailType emailType, ManagerActionDTO actionData = null)
        {
            LeaveEmailContextDTO context = GetLeaveEmailContext(reqID);

            NotificationDTO _objMail = new NotificationDTO();
            _objMail.EmailCategory = "Leave Application";

            _leaveEmailObj = context;
            _isLeave = true;

            switch(emailType)
            {
                case LeaveEmailType.InitialSubmission:
                    {
                        return SendInitialSubmissionEmail(context, _objMail);
                    }

                case LeaveEmailType.ManagerResponse:
                    {
                        return SendManagerResponseEmail(context, _objMail, actionData);
                    }

                case LeaveEmailType.HRResponse:
                    {
                        return SendHRResponseEmail(context, _objMail, actionData);
                    }

                case LeaveEmailType.CancelRequest:
                    {
                        return SendCancellationEmail(context, _objMail);
                    }

                default:
                    {
                        _isLeave = false;
                        return false;
                    }
            }

        }
        #endregion

        #region Get Leave Email Context
        private LeaveEmailContextDTO GetLeaveEmailContext(int reqID)
        {
            LeaveEmailContextDTO context = new LeaveEmailContextDTO();
            context.LeaveDayDetails = new List<DayDetailsDTO>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.GetCompleteLeaveEmailInfo_V1", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@RequestID", reqID);

                conn.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    // --- FIRST RESULT SET: Main Leave Info ---
                    if (reader.Read())
                    {
                        context.RequestID = reqID;
                        context.LogID = reader.IsDBNull(reader.GetOrdinal("LogID")) ? 0 : reader.GetInt32(reader.GetOrdinal("LogID"));
                        context.ThreadMessageId = reader.IsDBNull(reader.GetOrdinal("ThreadMessageID")) ? null : reader.GetString(reader.GetOrdinal("ThreadMessageID"));
                        context.ApplicantID = reader.GetInt32(reader.GetOrdinal("ApplicantID"));
                        context.ApplicantEmail = reader.GetString(reader.GetOrdinal("ApplicantEmail"));
                        context.ApplicantName = reader.GetString(reader.GetOrdinal("ApplicantName"));
                        context.ApplicantDeptID = reader.GetInt32(reader.GetOrdinal("ApplicantDeptID"));
                        context.ApplicantDept = reader.GetString(reader.GetOrdinal("ApplicantDept"));
                        context.ApplicantLocn = reader.IsDBNull(reader.GetOrdinal("ApplicantLocn")) ? 0 : reader.GetInt32(reader.GetOrdinal("ApplicantLocn"));
                        context.ApproverName = reader.IsDBNull(reader.GetOrdinal("ApproverName")) ? null : reader.GetString(reader.GetOrdinal("ApproverName"));
                        context.AppliedOn = reader.GetDateTime(reader.GetOrdinal("AppliedOn"));
                        context.CurrentStatus = (LeaveStatus)reader.GetInt32(reader.GetOrdinal("CurrentStatus"));
                        context.LeaveType = reader.GetString(reader.GetOrdinal("LeaveName"));
                        context.LeaveStartDate = reader.GetDateTime(reader.GetOrdinal("LeaveStartDate"));
                        context.LeaveEndDate = reader.GetDateTime(reader.GetOrdinal("LeaveEndDate"));
                        context.TotalDays = reader.GetDecimal(reader.GetOrdinal("TotalDays"));
                        context.Reason = reader.GetString(reader.GetOrdinal("Reason"));
                        context.HRName = reader.GetString(reader.GetOrdinal("HRName"));
                        context.ApproverEmail = reader.IsDBNull(reader.GetOrdinal("ApproverEmail")) ? null : reader.GetString(reader.GetOrdinal("ApproverEmail"));
                    }

                    // --- SECOND RESULT SET: Leave Day Details ---
                    if (reader.NextResult())
                    {
                        while (reader.Read())
                        {
                            DayDetailsDTO dayDetail = new DayDetailsDTO
                            {
                                LeaveDayDetailID = reader.IsDBNull(reader.GetOrdinal("LeaveDayDetailID")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("LeaveDayDetailID")),
                                LeaveDate = reader.IsDBNull(reader.GetOrdinal("LeaveDate")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("LeaveDate")),
                                DayType = reader.IsDBNull(reader.GetOrdinal("DayType")) ? null : reader.GetString(reader.GetOrdinal("DayType")),
                                DayCreatedOn = reader.IsDBNull(reader.GetOrdinal("DayCreatedOn")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("DayCreatedOn")),
                                DayModifiedOn = reader.IsDBNull(reader.GetOrdinal("DayModifiedOn")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("DayModifiedOn"))
                            };

                            context.LeaveDayDetails.Add(dayDetail);
                        }
                    }
                }
            }

            return context;
        }
        #endregion

        #region Initial Submission Mail
        private bool SendInitialSubmissionEmail(LeaveEmailContextDTO context, NotificationDTO objMail)
        {
            //Set recipients
            objMail.to = $"{context.ApproverEmail};{context.ApplicantEmail};rutang@uciny.com";
            objMail.cc = GetCCRecipients(context.ApplicantLocn, context.ApplicantDeptID, context.ApplicantID);

            //Set Subject and Body
            objMail.subject = _AppConfig.GetValue(Common.ConfigType.SUBJECT_OF_LEAVE_SUBMISSION_EMAILS);
            objMail.subject = objMail.subject.Replace("{Username}", context.ApplicantName);

            objMail.body = BuildLeaveSubmissionEmailBody(context);


            SendMail(objMail);

            return true;
        }
        #endregion

        #region Get CC Recipients by Dept & Locn
        private string GetCCRecipients(int location, int department, int userid)
        {
            string ccList = null;
            using(SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("[dbo].[GetCCListbyLocationandDept]", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Location", location);
                cmd.Parameters.AddWithValue("@Department", department);
                cmd.Parameters.AddWithValue("@UserID", userid);

                conn.Open();
                using(SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        ccList = Convert.ToString(reader["Value"]);
                    }
                }
            }

            return ccList;
        }
        #endregion

        #region Build Leave Submission Email Body
        public string BuildLeaveSubmissionEmailBody(LeaveEmailContextDTO _context)
        {
            string EmailBody = _AppConfig.GetTemplate(Common.TemplateType.Leave_Application_Email_Tempalte);

            // Basic replacements
            EmailBody = EmailBody.Replace("{{ApplicantName}}", _context.ApplicantName ?? string.Empty);
            EmailBody = EmailBody.Replace("{{ApplicantDept}}", _context.ApplicantDept ?? string.Empty);
            EmailBody = EmailBody.Replace("{{LeaveType}}", _context.LeaveType ?? string.Empty);
            EmailBody = EmailBody.Replace("{{LeaveStartDate}}", _context.LeaveStartDate.ToString("MMM dd, yyyy"));
            EmailBody = EmailBody.Replace("{{LeaveEndDate}}", _context.LeaveEndDate.ToString("MMM dd, yyyy"));
            EmailBody = EmailBody.Replace("{{AppliedOn}}", _context.AppliedOn.ToString("MMM dd, yyyy"));
            EmailBody = EmailBody.Replace("{{TotalDays}}", Convert.ToString(_context.TotalDays));
            EmailBody = EmailBody.Replace("{{Reason}}", _context.Reason ?? string.Empty);
            EmailBody = EmailBody.Replace("{{ApplicationURL}}", _AppConfig.GetValue(Common.ConfigType.CURRENT_SITE_BASE_URL));

            // --- Build dynamic Day-wise Breakdown ---
            string dayDetailsHtml = string.Empty;

            if (_context.LeaveDayDetails != null && _context.LeaveDayDetails.Any())
            {
                StringBuilder sb = new StringBuilder();

                foreach (var day in _context.LeaveDayDetails)
                {
                    string formattedDay = day.LeaveDate?.ToString("MMM dd, yyyy") ?? "-";
                    string formattedWeekday = day.LeaveDate?.ToString("dddd") ?? "-";
                    string formattedType = day.DayType ?? "-";

                    sb.Append($@"
                <div style='display: flex; justify-content: space-between; border-bottom: 1px solid #e8eef5; padding: 4px 0;'>
                    <span style='font-weight: 600; color: #1f2937;'>{formattedDay}</span>
                    <span style='color: #5c6672; font-size: 12px;'>{formattedWeekday}</span>
                    <span style='color: #0e5da7; font-weight: 600;'>{formattedType}</span>
                </div>");
                }

                dayDetailsHtml = sb.ToString();
            }
            else
            {
                // Fallback if no day details found
                dayDetailsHtml = @"<div class='day-detail-item'><span>No specific leave day details found.</span></div>";
            }

            // Replace the section inside <div class="day-details-grid">...</div>
            EmailBody = EmailBody.Replace("{{DayDetailsGrid}}", dayDetailsHtml);



            return EmailBody;
        }


        #endregion

        #region Manager Response Email
        private bool SendManagerResponseEmail(LeaveEmailContextDTO context, NotificationDTO objMail, ManagerActionDTO actionData)
        {
           
            objMail.to = $"{context.ApplicantEmail};rutang@uciny.com";
            
            objMail.cc = GetCCRecipients(context.ApplicantLocn, context.ApplicantDeptID, context.ApplicantID);
            objMail.subject = _AppConfig.GetValue(Common.ConfigType.SUBJECT_OF_LEAVE_SUBMISSION_EMAILS);
            objMail.subject = objMail.subject.Replace("{Username}", context.ApplicantName);

            objMail.body = BuildManagerResponseEmailBody(context, actionData);

            SendMail(objMail);
            return true;
        }
        #endregion

        #region Build Manager Response Email Body
        //private string BuildManagerResponseEmailBody(LeaveEmailContextDTO context, ManagerActionDTO actionData)
        //{
        //    string EmailBody = _AppConfig.GetTemplate(Common.TemplateType.Manager_Leave_Response_Email_Tempalte);

        //    EmailBody = EmailBody.Replace("{{ApplicantName}}", context.ApplicantName);
        //    if(actionData.Response.ToLower() == "approved")
        //    {
        //        EmailBody = EmailBody.Replace("{{responsestatus}}", "background-color: #B8F0BB;\r\n      border: 2px solid #22c55e;");
        //        EmailBody = EmailBody.Replace("{{iconcolor}}", "color: #22c55e;");
        //        EmailBody = EmailBody.Replace("{{Emoji}}", "✅");
        //        EmailBody = EmailBody.Replace("{{textcolor}}", "color: #047857;");
        //    }
        //    if (actionData.Response.ToLower() == "rejected")
        //    {
        //        EmailBody = EmailBody.Replace("{{responsestatus}}", "background-color: #fef2f2;\r\n      border: 2px solid #ef4444;");
        //        EmailBody = EmailBody.Replace("{{color}}", "color: #ef4444;");
        //        EmailBody = EmailBody.Replace("{{Emoji}}", "❌");
        //        EmailBody = EmailBody.Replace("{{textcolor}}", "color: #dc2626;");
        //    }
        //    EmailBody = EmailBody.Replace("{{Response}}", actionData.Response);
        //    EmailBody = EmailBody.Replace("{{Comment}}", actionData.Comment);
        //    EmailBody = EmailBody.Replace("{{ResponseDate:MMMM dd, yyyy 'at' hh:mm tt}}", DateTime.UtcNow.ToString("MMMM dd, yyyy 'at' hh:mm tt"));

        //    return EmailBody;
        //}

        private string BuildManagerResponseEmailBody(LeaveEmailContextDTO context, ManagerActionDTO actionData)
        {
            string EmailBody = _AppConfig.GetTemplate(Common.TemplateType.Manager_Leave_Response_Email_Tempalte);
            
            // Common Replacements
            EmailBody = EmailBody.Replace("{{ApplicantName}}", context.ApplicantName ?? "-");
            EmailBody = EmailBody.Replace("{{ApplicantDept}}", context.ApplicantDept ?? "-");
            EmailBody = EmailBody.Replace("{{RequestID}}", context.RequestID.ToString());
            EmailBody = EmailBody.Replace("{{AppliedOn}}", context.AppliedOn.ToString("MMM dd, yyyy") ?? "-");
            EmailBody = EmailBody.Replace("{{LeaveType}}", context.LeaveType ?? "-");
            EmailBody = EmailBody.Replace("{{TotalDays}}", context.TotalDays.ToString());
            EmailBody = EmailBody.Replace("{{LeaveStartDate}}", context.LeaveStartDate.ToString("MMM dd, yyyy") ?? "-");
            EmailBody = EmailBody.Replace("{{LeaveEndDate}}", context.LeaveEndDate.ToString("MMM dd, yyyy") ?? "-");
            EmailBody = EmailBody.Replace("{{Reason}}", context.Reason ?? "-");
            EmailBody = EmailBody.Replace("{{Comment}}", string.IsNullOrWhiteSpace(actionData.Comment) ? "No comments provided." : actionData.Comment);
            EmailBody = EmailBody.Replace("{{ModUser}}", context.ApproverName ?? "-");

            // Build Day Details Grid
            StringBuilder dayDetailsBuilder = new StringBuilder();
            if (context.LeaveDayDetails != null && context.LeaveDayDetails.Any())
            {
                foreach (var day in context.LeaveDayDetails)
                {
                    string formattedDay = day.LeaveDate?.ToString("MMM dd, yyyy") ?? "-";
                    string formattedWeekday = day.LeaveDate?.ToString("dddd") ?? "-";
                    string formattedType = day.DayType ?? "-";

                    dayDetailsBuilder.Append($@"
                <div style='display: flex; justify-content: space-between; border-bottom: 1px solid #e8eef5; padding: 4px 0;'>
                    <span style='font-weight: 600; color: #1f2937;'>{formattedDay}</span>
                    <span style='color: #5c6672; font-size: 12px;'>{formattedWeekday}</span>
                    <span style='color: #0e5da7; font-weight: 600;'>{formattedType}</span>
                </div>");
                }
            }
            else
            {
                dayDetailsBuilder.Append("<p style='color: #888; font-size: 12px;'>No day details available.</p>");
            }

            EmailBody = EmailBody.Replace("{{DayDetailsGrid}}", dayDetailsBuilder.ToString());

            // Handle Approval / Rejection Styling
            string response = actionData.Response?.ToLower() ?? "";
            EmailBody = EmailBody.Replace("{{Response}}", actionData.Response ?? "-");

            if (response == "approved")
            {
                EmailBody = EmailBody.Replace("#80b3ff", "#22c55e"); // Change accent color to green
            }
            else if (response == "rejected")
            {
                EmailBody = EmailBody.Replace("#80b3ff", "#ef4444"); // Change accent color to red
            }

            return EmailBody;
        }

        #endregion


        #region HR Response Email
        private bool SendHRResponseEmail(LeaveEmailContextDTO context, NotificationDTO objMail, ManagerActionDTO actionData)
        {
            objMail.to = $"{context.ApplicantEmail};rutang@uciny.com";
            objMail.cc = GetCCRecipients(context.ApplicantLocn, context.ApplicantDeptID, context.ApplicantID);
            objMail.subject = _AppConfig.GetValue(Common.ConfigType.SUBJECT_OF_LEAVE_SUBMISSION_EMAILS);
            objMail.subject = objMail.subject.Replace("{Username}", context.ApplicantName);

            objMail.body = BuildHRResponseEmailBody(context, actionData);

            SendMail(objMail);
            return true;
        }
        #endregion

        #region Build HR Response Email Body
        private string BuildHRResponseEmailBody(LeaveEmailContextDTO context, ManagerActionDTO actionData)
        {
            string EmailBody = _AppConfig.GetTemplate(Common.TemplateType.HR_Leave_Response_Email_Tempalte);

            // --- Common Replacements ---
            EmailBody = EmailBody.Replace("{{ApplicantName}}", context.ApplicantName ?? "-");
            EmailBody = EmailBody.Replace("{{ApplicantDept}}", context.ApplicantDept ?? "-");
            EmailBody = EmailBody.Replace("{{RequestID}}", context.RequestID.ToString());
            EmailBody = EmailBody.Replace("{{AppliedOn}}", context.AppliedOn.ToString("MMM dd, yyyy") ?? "-");
            EmailBody = EmailBody.Replace("{{LeaveType}}", context.LeaveType ?? "-");
            EmailBody = EmailBody.Replace("{{TotalDays}}", context.TotalDays.ToString());
            EmailBody = EmailBody.Replace("{{LeaveStartDate}}", context.LeaveStartDate.ToString("MMM dd, yyyy") ?? "-");
            EmailBody = EmailBody.Replace("{{LeaveEndDate}}", context.LeaveEndDate.ToString("MMM dd, yyyy") ?? "-");
            EmailBody = EmailBody.Replace("{{Reason}}", context.Reason ?? "-");
            EmailBody = EmailBody.Replace("{{Comment}}", string.IsNullOrWhiteSpace(actionData.Comment) ? "No comments provided." : actionData.Comment);
            EmailBody = EmailBody.Replace("{{ModUser}}", context.HRName ?? "-");
            EmailBody = EmailBody.Replace("{{Response}}", actionData.Response ?? "-");

            // --- Day Details Grid Builder ---
            StringBuilder dayDetailsBuilder = new StringBuilder();
            if (context.LeaveDayDetails != null && context.LeaveDayDetails.Any())
            {
                foreach (var day in context.LeaveDayDetails)
                {
                    string formattedDay = day.LeaveDate?.ToString("MMM dd, yyyy") ?? "-";
                    string formattedWeekday = day.LeaveDate?.ToString("dddd") ?? "-";
                    string formattedType = day.DayType ?? "-";

                    dayDetailsBuilder.Append($@"
                <div style='display: flex; justify-content: space-between; border-bottom: 1px solid #e8eef5; padding: 4px 0;'>
                    <span style='font-weight: 600; color: #1f2937;'>{formattedDay}</span>
                    <span style='color: #5c6672; font-size: 12px;'>{formattedWeekday}</span>
                    <span style='color: #0e5da7; font-weight: 600;'>{formattedType}</span>
                </div>");
                }
            }
            else
            {
                dayDetailsBuilder.Append("<p style='color: #888; font-size: 12px;'>No day details available.</p>");
            }

            EmailBody = EmailBody.Replace("{{DayDetailsGrid}}", dayDetailsBuilder.ToString());

            // --- Response-based Styling ---
            string response = actionData.Response?.ToLower() ?? "";

            if (response == "approved")
            {
                // Make entire accent (blue) elements green
                EmailBody = EmailBody.Replace("#80b3ff", "#22c55e"); // Primary accent color (green)
                EmailBody = EmailBody.Replace("#5a9bff", "#16a34a"); // Gradient darker shade
            }
            else if (response == "rejected")
            {
                // Make entire accent (blue) elements red
                EmailBody = EmailBody.Replace("#80b3ff", "#ef4444"); // Primary accent color (red)
                EmailBody = EmailBody.Replace("#5a9bff", "#b91c1c"); // Gradient darker shade
            }

            return EmailBody;
        }

        #endregion


        #region Leave Cancellation Email
        private bool SendCancellationEmail(LeaveEmailContextDTO context, NotificationDTO objMail)
        {
            objMail.to = $"{context.ApproverEmail};rutang@uciny.com";
            objMail.cc = GetCCRecipients(context.ApplicantLocn, context.ApplicantDeptID, context.ApplicantID);
            objMail.subject = _AppConfig.GetValue(Common.ConfigType.SUBJECT_OF_LEAVE_SUBMISSION_EMAILS);
            objMail.subject = objMail.subject.Replace("{Username}", context.ApplicantName);

            objMail.body = BuildCancellationEmailBody(context);

            SendMail(objMail);

            return true;
        }
        #endregion

        #region Build Leave Cancellation Email Body
        private string BuildCancellationEmailBody(LeaveEmailContextDTO context)
        {
            string EmailBody = _AppConfig.GetTemplate(Common.TemplateType.Leave_Cancellation_Email_Template);

            EmailBody = EmailBody.Replace("{{ApplicantName}}", context.ApplicantName);
            EmailBody = EmailBody.Replace("{{CancelledOn}}", DateTime.UtcNow.ToString("MMM dd, yyyy"));
            EmailBody = EmailBody.Replace("{{ApplicantDept}}", context.ApplicantDept);
            EmailBody = EmailBody.Replace("{{OriginalAppliedDate}}", context.AppliedOn.ToString("MMM dd, yyyy"));
            EmailBody = EmailBody.Replace("{{LeaveType}}", context.LeaveType);
            EmailBody = EmailBody.Replace("{{TotalDays}}", context.TotalDays.ToString());
            EmailBody = EmailBody.Replace("{{LeaveStartDate}}", context.LeaveStartDate.ToString("MMM dd, yyyy"));
            EmailBody = EmailBody.Replace("{{LeaveEndDate}}", context.LeaveEndDate.ToString("MMM dd, yyyy"));

            StringBuilder dayDetailsBuilder = new StringBuilder();
            if (context.LeaveDayDetails != null && context.LeaveDayDetails.Any())
            {
                foreach (var day in context.LeaveDayDetails)
                {
                    string formattedDay = day.LeaveDate?.ToString("MMM dd, yyyy") ?? "-";
                    string formattedWeekday = day.LeaveDate?.ToString("dddd") ?? "-";
                    string formattedType = day.DayType ?? "-";

                    dayDetailsBuilder.Append($@"
                <div style='display: flex; justify-content: space-between; border-bottom: 1px solid #e8eef5; padding: 4px 0;'>
                    <span style='font-weight: 600; color: #1f2937;'>{formattedDay}</span>
                    <span style='color: #5c6672; font-size: 12px;'>{formattedWeekday}</span>
                    <span style='color: #0e5da7; font-weight: 600;'>{formattedType}</span>
                </div>");
                }
            }
            else
            {
                dayDetailsBuilder.Append("<p style='color: #888; font-size: 12px;'>No day details available.</p>");
            }

            EmailBody = EmailBody.Replace("{{DayDetailsGrid}}", dayDetailsBuilder.ToString());

            return EmailBody;
        }
        #endregion

        #endregion

        #region Notify Approver

        public bool SendNotifyApprover(int ManagerId, int UserId, int TimesheetId)
        {
            NotificationDTO _objMail = new NotificationDTO();

            NotifyApprover objData = CreateNotifyApproverObject(ManagerId, UserId, TimesheetId);
            _objMail.EmailCategory = "Reminder: Approve Pending Timesheets";
            _objMail.to = objData.Email;
            _objMail.subject = _AppConfig.GetValue(Common.ConfigType.NOTIFY_APPROVER_EMAIL_SUBJECT);
            _objMail.subject = _objMail.subject.Replace("{{tsDuration}}", objData.tsDuration);
            _objMail.subject = _objMail.subject.Replace("{{UserName}}", objData.UserName);
            _objMail.body = CreateNotifyApproverBody(objData);

            if (string.IsNullOrEmpty(_objMail.to) || string.IsNullOrEmpty(_objMail.body))
            {
                // return false if email or body is invalid
                return false;
            }

            SendMail(_objMail);
            return true;

        }

        private string CreateNotifyApproverBody(NotifyApprover objEmail)
        {
            string EmailBody = _AppConfig.GetTemplate(Common.TemplateType.Notify_Approver_Template);

            EmailBody = EmailBody.Replace("{{ManagerName}}", objEmail.ManagerName);
            EmailBody = EmailBody.Replace("{{UserName}}", objEmail.UserName);
            EmailBody = EmailBody.Replace("{{DaysDue}}", objEmail.DaysDue.ToString());
            EmailBody = EmailBody.Replace("{{UserID}}", objEmail.UserID.ToString());
            EmailBody = EmailBody.Replace("{{TimesheetID}}", objEmail.TimesheetID.ToString());
            EmailBody = EmailBody.Replace("{{tsDuration}}", objEmail.tsDuration);
            EmailBody = EmailBody.Replace("{{SubmissionDate}}", objEmail.SubmittedOn.ToString());
            EmailBody = EmailBody.Replace("{{SubmissionComments}}", objEmail.SubmissionComment.ToString());
            EmailBody = EmailBody.Replace("{{URL}}", _AppConfig.GetValue(Common.ConfigType.CURRENT_SITE_BASE_URL) + "?redirect=ApprovalStatus");

            Console.WriteLine(EmailBody.ToString());
            return EmailBody;
        }

        private NotifyApprover CreateNotifyApproverObject(int ManagerId, int UserId, int TimesheetId)
        {

            NotifyApprover objEmail = new NotifyApprover();
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                SqlCommand cmd = new SqlCommand("dbo.GetNotifyApproverMail", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@ManagerId", ManagerId);
                cmd.Parameters.AddWithValue("@UserID", UserId);
                cmd.Parameters.AddWithValue("@TimesheetID", TimesheetId);
                conn.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        objEmail.UserID = reader.GetInt32(reader.GetOrdinal("UserID"));
                        objEmail.ManagerId = reader.GetInt32(reader.GetOrdinal("ManagerId"));
                        objEmail.UserName = reader.GetString(reader.GetOrdinal("UserName"));
                        objEmail.TimesheetID = reader.GetInt32(reader.GetOrdinal("TimesheetID"));
                        objEmail.Email = reader.GetString(reader.GetOrdinal("ManagerEmail"));
                        objEmail.ManagerName = reader.GetString(reader.GetOrdinal("ManagerName"));
                        objEmail.SubmittedOn = reader.GetDateTime(reader.GetOrdinal("SubmittedOn"));
                        objEmail.SubmissionComment = reader.IsDBNull(reader.GetOrdinal("SubmissionComment")) ? " " : reader.GetString(reader.GetOrdinal("SubmissionComment"));
                        objEmail.tsDuration = reader.GetString(reader.GetOrdinal("tsDuration"));
                        objEmail.DaysDue = reader.GetInt32(reader.GetOrdinal("DaysDue"));
                    }
                }
            }

            return objEmail;
        }

        #endregion
    }
}