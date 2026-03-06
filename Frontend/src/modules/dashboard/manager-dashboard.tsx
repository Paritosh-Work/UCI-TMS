// == responsive ==

"use client";

import { Card, CardContent, CardHeader, CardTitle } from "../../ui/card";
import { Badge } from "../../ui/badge";
import { Clock, UserCheck, TrendingUp, Eye, ExternalLink, Building, Users } from "lucide-react";
import { LeaveHistoryModal } from "../../modals/leave-history-modal";
import { ManagedUsersModal } from "../../modals/managed-users-modal";
import { MissingTimesheetModal } from "../../modals/missing-timesheet-modal";
import { useState, useEffect } from "react";
import { useNavigate } from "react-router-dom";
import { apiClient } from "../../lib/apiClient";
import { ScrollArea } from "../../ui/scroll-area";

interface ManagerDashboardProps {
  userRoles: string[];
}

interface TeamAttendanceRecord {
  userName: string | null;
  leaveName: string | null;
  dayType: string | null;
  leaveDate: string | null;
  presentToday: number;
  teamSize: number;
}

export function ManagerDashboard({ userRoles }: ManagerDashboardProps) {
  const navigate = useNavigate();
  const [isLeaveModalOpen, setIsLeaveModalOpen] = useState(false);
  const [isManagedUsersModalOpen, setIsManagedUsersModalOpen] = useState(false);
  const [isMissingTimesheetModalOpen, setIsMissingTimesheetModalOpen] = useState(false);
  const [missingTimesheetCount, setMissingTimesheetCount] = useState(0);
  const [pendingTimesheetCount, setPendingTimesheetCount] = useState(0);
  const [pendingLeavesCount, setPendingLeavesCount] = useState(0);
  const [managedUsersCount, setManagedUsersCount] = useState(0);
  const [teamAttendanceData, setTeamAttendanceData] = useState<TeamAttendanceRecord[]>([]);
  const [presentCount, setPresentCount] = useState(0);
  const [teamSize, setTeamSize] = useState(0);

  useEffect(() => {
    const fetchDashboardData = async () => {
      try {
        // Fetch missing timesheet count
        const defaultersResponse = await apiClient.get(
          "/Dashboard/getmanagerdefaulters"
        );
        if (defaultersResponse.data && Array.isArray(defaultersResponse.data)) {
          // Count unique users instead of total entries
          const uniqueUsers = new Set(defaultersResponse.data.map((d: any) => d.userId));
          setMissingTimesheetCount(uniqueUsers.size || 0);
        }

        // Fetch pending approvals count
        const pendingApprovalsResponse = await apiClient.get(
          "/Dashboard/getpendingapprovalscount"
        );
        console.log("Pending Approvals API Response:", pendingApprovalsResponse);
        
        // Check if response is directly the data or wrapped
        const responseData = pendingApprovalsResponse.data || pendingApprovalsResponse;
        
        if (responseData) {
          // Handle new response structure with totalPendingTSCount and totalPendingLeavesCount
          if (
            typeof responseData === "object" &&
            (responseData.totalPendingTSCount !== undefined ||
             responseData.totalPendingLeavesCount !== undefined)
          ) {
            const tsCount = responseData.totalPendingTSCount ?? 0;
            const leavesCount = responseData.totalPendingLeavesCount ?? 0;
            console.log("Setting counts - TS:", tsCount, "Leaves:", leavesCount);
            setPendingTimesheetCount(tsCount);
            setPendingLeavesCount(leavesCount);
          } else if (
            typeof responseData === "object" &&
            responseData.pendingApprovals !== undefined
          ) {
            // Fallback for old response structure
            setPendingTimesheetCount(
              responseData.pendingApprovals || 0
            );
            setPendingLeavesCount(0);
          } else {
            // Handle if response is a direct number (old format)
            setPendingTimesheetCount(responseData || 0);
            setPendingLeavesCount(0);
          }
        }
        console.log("Pending count response: ",responseData);
        // Fetch managed users count
        const managedUsersResponse = await apiClient.get(
          "/Dashboard/getmanagedusers"
        );
        console.log("Managed Users API Response:", managedUsersResponse);
        if (managedUsersResponse.data) {
          // Handle different response structures
          let usersArray: any[] = [];
          if (Array.isArray(managedUsersResponse.data)) {
            usersArray = managedUsersResponse.data;
          } else if (
            typeof managedUsersResponse.data === "object" &&
            Array.isArray(managedUsersResponse.data.data)
          ) {
            usersArray = managedUsersResponse.data.data;
          } else if (
            typeof managedUsersResponse.data === "object" &&
            Array.isArray(managedUsersResponse.data.users)
          ) {
            usersArray = managedUsersResponse.data.users;
          }
          console.log("Parsed users array length:", usersArray.length);
          setManagedUsersCount(usersArray.length || 0);
        }

        // Fetch team attendance data
        console.log("Fetching team attendance data from /Dashboard/getteamattendance");
        const teamAttendanceResponse = await apiClient.get(
          "/Dashboard/getteamattendance"
        ).catch((error) => {
          console.error("Error fetching team attendance data:", error);
          console.error("Error details:", error.response?.data || error.message);
          return { data: [] };
        });
        
        console.log("Team Attendance API Response:", teamAttendanceResponse);
        console.log("Team Attendance API Response Data:", teamAttendanceResponse?.data);
        
        if (teamAttendanceResponse?.data) {
          // Handle both array and single object responses
          const data = Array.isArray(teamAttendanceResponse.data) 
            ? teamAttendanceResponse.data 
            : [teamAttendanceResponse.data];
          
          console.log("Processed team attendance data:", data);
          setTeamAttendanceData(data);
          
          // Get totals from first record (they should be the same across all records)
          if (data.length > 0) {
            setPresentCount(data[0].presentToday || 0);
            setTeamSize(data[0].teamSize || 0);
            console.log("Set counts - Present:", data[0].presentToday, "Team Size:", data[0].teamSize);
          }
        } else {
          console.warn("No team attendance data received from API");
        }
      } catch (error) {
        console.error("Error fetching dashboard data:", error);
      }
    };

    fetchDashboardData();
  }, []);

  const handleReviewApprovals = () => {
    navigate("/pending-approvals/leave");
  };

  return (
    <div className="space-y-6">
      {/* Metric Cards Row - Responsive */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
        <div className="bg-white rounded-lg p-4 border-2 border-orange-200 relative">
          <div className="flex items-center gap-3">
            <div className="w-10 h-10 bg-orange-500 rounded-lg flex items-center justify-center">
              <Clock className="w-5 h-5 text-white" />
            </div>
            <div className="flex-1">
              <div className="text-xl font-bold text-black-600">
                {pendingTimesheetCount}TS, {pendingLeavesCount}L
              </div>
              <div className="text-sm text-gray-600">Pending Approvals</div>
            </div>
            <ExternalLink
              className="w-5 h-5 text-gray-400 hover:text-gray-600 transition-colors cursor-pointer" 
              onClick={handleReviewApprovals}
            />
          </div>
        </div>

        <div 
          className="bg-white rounded-lg p-4 border-2 border-green-200 cursor-pointer hover:shadow-md transition-shadow relative"
          onClick={() => setIsManagedUsersModalOpen(true)}
        >
          <div className="flex items-center gap-3">
            <div className="w-10 h-10 bg-green-500 rounded-lg flex items-center justify-center">
              <UserCheck className="w-5 h-5 text-white" />
            </div>
            <div className="flex-1">
              <div className="text-2xl font-bold text-black-600">
                {managedUsersCount}
              </div>
              <div className="text-sm text-gray-600">Managed Users</div>
            </div>
            <Eye className="w-5 h-5 text-gray-400 hover:text-gray-600 transition-colors" />
          </div>
        </div>

        <div 
          className="bg-white rounded-lg p-4 border-2 border-blue-200 cursor-pointer hover:shadow-md transition-shadow relative"
          onClick={() => setIsMissingTimesheetModalOpen(true)}
        >
          <div className="flex items-center gap-3">
            <div className="w-10 h-10 bg-blue-500 rounded-lg flex items-center justify-center">
              <Clock className="w-5 h-5 text-white" />
            </div>
            <div className="flex-1">
              <div className="text-2xl font-bold text-black-600">
                {missingTimesheetCount}
              </div>
              <div className="text-sm text-gray-600">Missing Timesheet</div>
            </div>
            <Eye className="w-5 h-5 text-gray-400 hover:text-gray-600 transition-colors" />
          </div>
        </div>
      </div>

      {/* Main Grid */}
      <div className="grid grid-cols-1 lg:grid-cols-10 gap-4">
        {/* Team Attendance Overview */}
        <div className="lg:col-span-5">
          <Card className="border-slate-200 shadow-sm h-full w-full flex flex-col">
            <CardHeader className="pb-2">
              <CardTitle className="text-lg font-semibold flex items-center gap-2 text-slate-800">
                <Building className="w-5 h-5" />
                Team Attendance Overview
              </CardTitle>
              <p className="text-sm text-slate-600">
                Team-wide Attendance Status
              </p>
            </CardHeader>
            <CardContent className="flex-1">
              <div className="grid grid-cols-3 sm:grid-cols-2 gap-6">
                <div className="text-center p-6 sm:p-8 bg-white rounded-lg shadow-sm border">
                  <div className="w-16 h-16 bg-green-100 rounded-full flex items-center justify-center mx-auto mb-3">
                    <div className="text-2xl font-bold text-black-600">{presentCount}</div>
                  </div>
                  <p className="text-sm font-semibold text-black-800">
                    Present
                  </p>
                  <p className="text-xs text-gray-600">In office today</p>
                </div>
                <div className="text-center p-6 sm:p-8 bg-white rounded-lg shadow-sm border">
                  <div className="w-16 h-16 bg-blue-100 rounded-full flex items-center justify-center mx-auto mb-3">
                    <div className="text-2xl font-bold text-black-600">{teamSize}</div>
                  </div>
                  <p className="text-sm font-semibold text-black-800">
                    Team Size
                  </p>
                  <p className="text-xs text-gray-600">Total team members</p>
                </div>
              </div>
            </CardContent>
          </Card>
        </div>

        {/* Absentee Details */}
        <div className="lg:col-span-5">
          <Card className="border-slate-200 shadow-sm h-full w-full flex flex-col">
            <CardHeader className="pb-2">
              <CardTitle className="text-lg font-semibold flex items-center gap-2 text-slate-800">
                <Users className="w-5 h-5" />
                Absentee Details
              </CardTitle>
              <p className="text-sm text-slate-600">
                Team members on leave today
              </p>
            </CardHeader>
            <CardContent className="flex-1 overflow-hidden">
              <ScrollArea className="h-full">
                {teamAttendanceData.filter(record => record.userName !== null && record.userName !== undefined).length === 0 ? (
                  <div className="text-center py-8 text-gray-500">
                    <p className="text-sm">No team members on leave today</p>
                  </div>
                ) : (
                  <div className="space-y-2 pr-4">
                    {teamAttendanceData
                      .filter(record => record.userName !== null && record.userName !== undefined)
                      .map((record, index) => (
                        <div
                          key={`${record.userName}-${index}`}
                          className="flex items-center justify-between p-3 bg-white rounded-lg shadow-sm border hover:bg-slate-50 transition-colors"
                        >
                          <div className="flex-1">
                            <p className="text-sm font-semibold text-slate-800">
                              {record.userName}
                            </p>
                            <div className="flex items-center gap-2 mt-1">
                              {record.leaveName && (
                                <Badge variant="outline" className="text-xs">
                                  {record.leaveName}
                                </Badge>
                              )}
                              {record.dayType && (
                                <span className="text-xs text-gray-600">
                                  {record.dayType}
                                </span>
                              )}
                            </div>
                          </div>
                        </div>
                      ))}
                  </div>
                )}
              </ScrollArea>
            </CardContent>
          </Card>
        </div>
      </div>

      {/* Updated Grid Section - Responsive */}

      {/* <div className="grid grid-cols-1 lg:grid-cols-12 gap-6"> */}
      {/* Recent Activity (8 cols on desktop) */}
      {/* <div className="lg:col-span-8">
          <div className="flex items-center gap-2 mb-4">
            <TrendingUp className="w-5 h-5 text-gray-600" />
            <h3 className="text-lg font-semibold text-gray-800">
              Recent Activity
            </h3>
          </div>
          <div className="space-y-3">
            <div className="flex items-center gap-3 p-3 bg-white rounded-lg shadow-sm border">
              <div className="w-3 h-3 bg-orange-500 rounded-full"></div>
              <div className="flex-1">
                <p className="text-sm font-medium text-gray-800">
                  Tushar Mishra applied for sick leave
                </p>
                <p className="text-xs text-gray-500">
                  Pending HR approval • 2 hours ago
                </p>
              </div>
              <Badge
                variant="outline"
                className="text-orange-600 border-orange-300 bg-orange-50"
              >
                pending
              </Badge>
            </div>
            <div className="flex items-center gap-3 p-3 bg-white rounded-lg shadow-sm border">
              <div className="w-3 h-3 bg-red-500 rounded-full"></div>
              <div className="flex-1">
                <p className="text-sm font-medium text-gray-800">
                  Shivam Soni July's 4th Week Timesheet
                </p>
                <p className="text-xs text-gray-500">Rejected • 1 day ago</p>
              </div>
              <Badge
                variant="outline"
                className="text-red-600 border-red-300 bg-red-50"
              >
                Rejected
              </Badge>
            </div>
            <div className="flex items-center gap-3 p-3 bg-white rounded-lg shadow-sm border">
              <div className="w-3 h-3 bg-green-500 rounded-full"></div>
              <div className="flex-1">
                <p className="text-sm font-medium text-gray-800">
                  Nancy Sheth casual leave request
                </p>
                <p className="text-xs text-gray-500">approved • 2 days ago</p>
              </div>
              <Badge
                variant="outline"
                className="text-green-600 border-green-300 bg-green-50"
              >
                approved
              </Badge>
            </div>
            <div className="flex items-center gap-3 p-3 bg-white rounded-lg shadow-sm border">
              <div className="w-3 h-3 bg-green-500 rounded-full"></div>
              <div className="flex-1">
                <p className="text-sm font-medium text-gray-800">
                  Kunal Mali submitted July's 3rd Week Timesheet
                </p>
                <p className="text-xs text-gray-500">approved • 3 days ago</p>
              </div>
              <Badge
                variant="outline"
                className="text-green-600 border-green-300 bg-green-50"
              >
                approved
              </Badge>
            </div>
          </div>
        </div> */}

      {/* Team Status (4 cols on desktop) */}
      {/* <Card className="lg:col-span-4 border-slate-200">
          <CardHeader className="pb-3">
            <div className="flex items-center justify-between">
              <CardTitle className="text-lg font-semibold flex items-center gap-2 text-slate-800">
                <UserCheck className="w-5 h-5" />
                Today's Team Status
              </CardTitle>
            </div>
          </CardHeader>
          <CardContent>
            <div className="space-y-3">
              <div className="flex items-center justify-between">
                <div className="flex items-center gap-3">
                  <div className="w-8 h-8 bg-gray-100 rounded-full flex items-center justify-center text-sm font-semibold text-gray-700">
                    PU
                  </div>
                  <span className="text-sm font-medium">Paritosh Unakar</span>
                </div>
                <Badge className="bg-red-400 text-white text-xs">
                  On Leave
                </Badge>
              </div>
              <div className="flex items-center justify-between">
                <div className="flex items-center gap-3">
                  <div className="w-8 h-8 bg-gray-100 rounded-full flex items-center justify-center text-sm font-semibold text-gray-700">
                    TM
                  </div>
                  <span className="text-sm font-medium">Tushar Mishra</span>
                </div>
                <Badge className="bg-yellow-400 text-white text-xs">
                  On Half Day
                </Badge>
              </div>
              <div className="flex items-center justify-between">
                <div className="flex items-center gap-3">
                  <div className="w-8 h-8 bg-gray-100 rounded-full flex items-center justify-center text-sm font-semibold text-gray-700">
                    VP
                  </div>
                  <span className="text-sm font-medium">Vrushti Patel</span>
                </div>
                <Badge className="bg-blue-400 text-white text-xs">WFH</Badge>
              </div>
              <div className="flex items-center justify-between">
                <div className="flex items-center gap-3">
                  <div className="w-8 h-8 bg-gray-100 rounded-full flex items-center justify-center text-sm font-semibold text-gray-700">
                    NS
                  </div>
                  <span className="text-sm font-medium">Nancy Sheth</span>
                </div>
                <Badge className="bg-purple-400 text-white text-xs">
                  Recruitment Drive
                </Badge>
              </div>
            </div>
          </CardContent>
        </Card> */}
      {/* </div> */}

      {/* <LeaveHistoryModal
        isOpen={isLeaveModalOpen}
        onClose={() => setIsLeaveModalOpen(false)}
      /> */}

      <ManagedUsersModal
        isOpen={isManagedUsersModalOpen}
        onClose={() => setIsManagedUsersModalOpen(false)}
      />

      <MissingTimesheetModal
        isOpen={isMissingTimesheetModalOpen}
        onClose={() => setIsMissingTimesheetModalOpen(false)}
      />
    </div>
  );
}
