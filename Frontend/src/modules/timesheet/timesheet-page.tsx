"use client"

import { useState, useEffect, useRef } from "react"
import { Button } from "../../ui/button"
import { Card, CardContent, CardHeader, CardTitle } from "../../ui/card"
import { Badge } from "../../ui/badge"
import { Input } from "../../ui/input"
import { Textarea } from "../../ui/textarea"
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "../../ui/select"
import { Collapsible, CollapsibleContent, CollapsibleTrigger } from "../../ui/collapsible"
import { Clock, Calendar, Plus, Edit, Trash2, Info, ChevronDown, Send, X, MessageSquare, ChevronRight } from "lucide-react"
import { Popover, PopoverContent, PopoverTrigger } from "../../ui/popover"
import { Switch } from "../../ui/switch"
import { BulkEntryModal } from "./bulk-entry-modal"
import { WeekSelector } from "./week-selector"
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogTrigger } from "../../ui/dialog"
import { CommentsModalEmp } from "../../modals/comments-emp"
import { toast } from "../../hooks/use-toast"
import { 
  Tooltip,
  TooltipContent,
  TooltipProvider,
  TooltipTrigger,
} from "../../ui/tooltip"
import { decodeHtmlEntities } from "../../lib/utils"

interface TimesheetEntry {
  lineID: number
  id: string
  engagement: string
  task: string
  hours: number
  minutes: number
  comments: string
  date: string
}

const createEmptyEntry = () => ({
  engagement: "",
  task: "",
  hours: 0,
  minutes: 0,
  comments: "",
})

interface TimesheetPageProps {
  sidebarOpen?: boolean
}

const TEXT_TRUNCATE_LIMIT = 28

export function TimesheetPage({ sidebarOpen = false }: TimesheetPageProps) {
  const [showNag1, setShowNag1] = useState(true)
  const [showPopup, setShowPopup] = useState(false)

  const [addEntryErrors, setAddEntryErrors] = useState({
    engagement: "",
    task: "",
    hours: "",
  });
  
  const [currentWeek, setCurrentWeek] = useState("")
  
  // Helper to check if currently viewed week is the current TS week
  const isViewingCurrentTSWeek = () => {
    if (!currentWeek || !v1CurrentWeekStartDate || !v1CurrentWeekEndDate) return false
    try {
      const [range, yearStr] = currentWeek.split(", ")
      const [startStr] = range.split(" - ")
      const monthsAbbr: Record<string, number> = { Jan:0, Feb:1, Mar:2, Apr:3, May:4, Jun:5, Jul:6, Aug:7, Sep:8, Oct:9, Nov:10, Dec:11 }
      const [monAbbr, dayStr] = startStr.split(" ")
      const monday = new Date(Number.parseInt(yearStr), monthsAbbr[monAbbr], Number.parseInt(dayStr))
      return checkIfWeekMatchesCurrentWeek(monday)
    } catch {
      return false
    }
  }
  const [selectedDate, setSelectedDate] = useState("Monday, August 18")
  const [isBulkModalOpen, setIsBulkModalOpen] = useState(false)
  const [isWeekSelectorOpen, setIsWeekSelectorOpen] = useState(false)
  const [isGuidelinesOpen, setIsGuidelinesOpen] = useState(false)
  const [isAddingEntry, setIsAddingEntry] = useState(false)
  const [editingEntry, setEditingEntry] = useState<string | null>(null)
  const [weekDays, setWeekDays] = useState([
    { day: "Mon", date: "18", full: "Monday, August 18", status: "filled", isWeekend: false, iso: "" },
    { day: "Tue", date: "19", full: "Tuesday, August 19", status: "filled", isWeekend: false, iso: "" },
    { day: "Wed", date: "20", full: "Wednesday, August 20", status: "filled", isWeekend: false, iso: "" },
    { day: "Thu", date: "21", full: "Thursday, August 21", status: "filled", isWeekend: false, iso: "" },
    { day: "Fri", date: "22", full: "Friday, August 22", status: "filled", isWeekend: false, iso: "" },
    { day: "Sat", date: "23", full: "Saturday, August 23", status: "optional", isWeekend: true, iso: "" },
    { day: "Sun", date: "24", full: "Sunday, August 24", status: "optional", isWeekend: true, iso: "" },
  ])

  const [newEntry, setNewEntry] = useState(createEmptyEntry)
  const [editEntryDraft, setEditEntryDraft] = useState(createEmptyEntry())

  // Dummy engagements and tasks
  const dummyEngagements = [
    { engagementID: 1, title: "Enterprise Resource Planning" },
    { engagementID: 2, title: "Customer Relationship Management" },
    { engagementID: 3, title: "Data Analytics Platform" }
  ]

  const dummyTasks: { [engagementID: number]: { taskID: number; taskName: string }[] } = {
    1: [
      { taskID: 101, taskName: "System Architecture & Design" },
      { taskID: 102, taskName: "Database Schema Design" },
      { taskID: 103, taskName: "API Development" },
      { taskID: 104, taskName: "Frontend Development" },
      { taskID: 105, taskName: "Testing & QA" },
      { taskID: 106, taskName: "Documentation" }
    ],
    2: [
      { taskID: 201, taskName: "API Integration Development" },
      { taskID: 202, taskName: "User Interface Design" },
      { taskID: 203, taskName: "Backend Services" },
      { taskID: 204, taskName: "Data Migration" },
      { taskID: 205, taskName: "Performance Optimization" }
    ],
    3: [
      { taskID: 301, taskName: "Data Pipeline Setup" },
      { taskID: 302, taskName: "Dashboard Development" },
      { taskID: 303, taskName: "Report Generation" },
      { taskID: 304, taskName: "Machine Learning Models" }
    ]
  }

  const [engagementOptions, setEngagementOptions] = useState<{ engagementID: number; title: string; startDate?: string; endDate?: string }[]>([])
  const [taskOptions, setTaskOptions] = useState<{ taskID: number; taskName: string }[]>([])

  const [timesheetId, setTimesheetId] = useState<number | null>(null)
  const [isSubmitOpen, setIsSubmitOpen] = useState(false)
  const [submitComment, setSubmitComment] = useState("")
  const [showSuccessToast, setShowSuccessToast] = useState(false)
  const [successMessage, setSuccessMessage] = useState<string>("Timesheet Submitted Successfully")
  const [warnMessage, setWarnMessage] = useState<string>("")
  const [showWarnToast, setShowWarnToast] = useState(false)
  const [originalEntry, setOriginalEntry] = useState<TimesheetEntry | null>(null)
  const [isViewingSpecificWeek, setIsViewingSpecificWeek] = useState(false)
  const [selectedWeekTimesheetId, setSelectedWeekTimesheetId] = useState<number | null>(null)
  const [timesheetStatus, setTimesheetStatus] = useState<number | null>(null)
  const [isSaving, setIsSaving] = useState(false)
  const [isCommentsDisabled, setIsCommentsDisabled] = useState(false)
  const [isGoToCurrentTSDisabled, setIsGoToCurrentTSDisabled] = useState(false)

  const [isCommentsOpen, setIsCommentsOpen] = useState(false)
  const [commentsData, setCommentsData] = useState<any[]>([])

  const [v1CurrentStartISO, setV1CurrentStartISO] = useState<string | null>(null)
  const [v1CurrentEndISO, setV1CurrentEndISO] = useState<string | null>(null)
  const [v1CurrentWeekStartDate, setV1CurrentWeekStartDate] = useState<Date | null>(null)
  const [v1CurrentWeekEndDate, setV1CurrentWeekEndDate] = useState<Date | null>(null)
  const [firstTimesheetStartDate, setFirstTimesheetStartDate] = useState<Date | null>(null)
  const [firstTimesheetStartISO, setFirstTimesheetStartISO] = useState<string | null>(null)
  const [rejectedCount, setRejectedCount] = useState<number>(2)
  const [rejectedRanges, setRejectedRanges] = useState<{ timesheetID: number; startDate: string; endDate: string }[]>([
    { timesheetID: 1, startDate: "2025-08-11", endDate: "2025-08-15" },
    { timesheetID: 2, startDate: "2025-08-04", endDate: "2025-08-08" }
  ])

  const handleNotify = () => {
    setShowPopup(true)
    setTimeout(() => {
      setShowPopup(false)
    }, 3000)
  }

  const [entries, setEntries] = useState<TimesheetEntry[]>([])

  // New state for weekly table view
  interface WeeklyTaskEntry {
    id: string
    engagementID: number
    engagementName: string
    taskID: number
    taskName: string
    times: { [dayKey: string]: { hours: number; minutes: number; comment: string; lineID?: number } }
  }

  const [weeklyEntries, setWeeklyEntries] = useState<WeeklyTaskEntry[]>([])
  const [selectedEngagements, setSelectedEngagements] = useState<Set<number>>(new Set()) // Track selected engagements
  const [expandedEngagements, setExpandedEngagements] = useState<Set<number>>(new Set())
  const [commentPopovers, setCommentPopovers] = useState<{ [key: string]: boolean }>({})
  const [commentTexts, setCommentTexts] = useState<{ [key: string]: string }>({})
  const [showWeekend, setShowWeekend] = useState(false)
  const [addingEngagementId, setAddingEngagementId] = useState<number | null>(null)
  const [addingTaskId, setAddingTaskId] = useState<string | null>(null)
  const [taskSelectOpen, setTaskSelectOpen] = useState(false)
  const [deleteConfirmOpen, setDeleteConfirmOpen] = useState(false)
  const [itemToDelete, setItemToDelete] = useState<{ type: 'engagement' | 'task', id: string | number, name: string, engagementID?: number, taskID?: number } | null>(null)
  const autosaveTimeoutRef = useRef<NodeJS.Timeout | null>(null)
  const [isAutosaving, setIsAutosaving] = useState(false)

  const getCurrentWeekDates = () => {
    return weekDays.map((day) => day.full)
  }

  const getCurrentWeekEntries = () => {
    const currentWeekDates = getCurrentWeekDates()
    return entries.filter((entry) => currentWeekDates.includes(entry.date))
  }

  const currentDayEntries = getCurrentWeekEntries().filter((entry) => entry.date === selectedDate)
  const totalHours = currentDayEntries.reduce((sum, entry) => sum + entry.hours + entry.minutes / 60, 0)

  // Calculate week total from weeklyEntries
  const calculateWeekTotal = () => {
    const totalMinutes = weeklyEntries.reduce((sum, entry) => {
      return sum + Object.values(entry.times).reduce((tSum, time) => tSum + time.hours * 60 + time.minutes, 0)
    }, 0)
    return totalMinutes / 60
  }

  const weekTotalMinutesRaw = getCurrentWeekEntries().reduce((sum, entry) => sum + entry.hours * 60 + entry.minutes, 0)
  const weekTotalHours = calculateWeekTotal()
  
  const formatWeeklyHours = (totalHours: number) => {
    const hours = Math.floor(totalHours)
    let minutes = Math.round((totalHours - hours) * 60)
    // Convert 60 minutes to 1 hour
    if (minutes >= 60) {
      const additionalHours = Math.floor(minutes / 60)
      const finalHours = hours + additionalHours
      minutes = minutes % 60
      return `${finalHours}h ${minutes}m`
    }
    return `${hours}h ${minutes}m`
  }

  const getDayHours = (dayFull: string) => {
    // Calculate from weeklyEntries instead of old entries array
    return weeklyEntries.reduce((sum, entry) => {
      const time = entry.times[dayFull] || { hours: 0, minutes: 0, comment: "" }
      return sum + time.hours + time.minutes / 60
    }, 0)
  }

  // Helper function to check if a date is within engagement date range
  const isDateWithinEngagementRange = (engagementID: number, dayISO: string): boolean => {
    const engagement = engagementOptions.find(e => e.engagementID === engagementID)
    if (!engagement || !engagement.startDate || !engagement.endDate) {
      // If no date range info, allow entry (backward compatibility)
      return true
    }
    
    try {
      const dayDate = new Date(dayISO)
      const startDate = new Date(engagement.startDate)
      const endDate = new Date(engagement.endDate)
      
      // Set time to midnight for accurate date comparison
      dayDate.setHours(0, 0, 0, 0)
      startDate.setHours(0, 0, 0, 0)
      endDate.setHours(0, 0, 0, 0)
      
      return dayDate >= startDate && dayDate <= endDate
    } catch (e) {
      console.error("Error checking engagement date range", e)
      return true // Allow entry on error
    }
  }

  // Autosave function with debounce
  const triggerAutosave = (entry: WeeklyTaskEntry, dayKey: string) => {
    // Clear existing timeout
    if (autosaveTimeoutRef.current) {
      clearTimeout(autosaveTimeoutRef.current)
    }

    // Set new timeout for 1 second
    autosaveTimeoutRef.current = setTimeout(async () => {
      const timeEntry = entry.times[dayKey] || { hours: 0, minutes: 0, comment: "", lineID: undefined }
      const day = weekDays.find(d => d.full === dayKey)
      if (!day) return

      // Calculate total day hours/minutes
      const allDayEntries = weeklyEntries
        .filter(e => e.engagementID === entry.engagementID)
        .map(e => e.times[dayKey] || { hours: 0, minutes: 0, comment: "", lineID: undefined })
      const dayTotalMinutes = allDayEntries.reduce((sum, t) => sum + t.hours * 60 + t.minutes, 0)
      const totalDayHours = Math.floor(dayTotalMinutes / 60)
      const totalDayMinutes = dayTotalMinutes % 60

      setIsAutosaving(true)
      try {
        // Always use POST - backend handles add/update/delete based on lineID and hours/minutes
        // If no lineID -> add
        // If lineID exists and hours/minutes not both 0 -> update
        // If lineID exists and hours/minutes both 0 -> delete (backend handles this)
        const res = await fetch(process.env.REACT_APP_API_URL + `/api/timesheet/save`, {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          credentials: "include",
          body: JSON.stringify({
            lineID: timeEntry.lineID ?? null, // Use existing lineID if available, otherwise null for new entry
            timesheetID: timesheetId ?? 0,
            engagementID: entry.engagementID,
            taskID: entry.taskID,
            hours: timeEntry.hours,
            minutes: timeEntry.minutes,
            date: `${day.iso}T00:00:00`,
            comment: timeEntry.comment || "",
            totalDayHours,
            totalDayMinutes,
            modUser: 0,
          })
        })

        // Get the response to extract status field (even if res.ok is false, API might return status -1)
        let responseData
        try {
          responseData = await res.json()
        } catch (e) {
          // If response is not JSON, throw the original error
          if (!res.ok) throw new Error(`${res.status}`)
          throw e
        }
        
        // Response format: {"status":2841,"message":"Timesheet Line updated!"} or {"status":1,"message":"..."} for delete
        // Error format: {"status":-1,"message":"Maximum daily hours limit exceeded. Please adjust the time."}
        const responseStatus = responseData?.status ?? responseData?.Status
        
        // If status is -1,-2, -3, or -4, it means the save failed - show error message but keep the cell value
        if (responseStatus === -1 ||responseStatus === -2|| responseStatus === -3 || responseStatus === -4) {
          const errorMessage = responseData?.message || "Failed to save time entry. Please try again."
          
          // Show error toast
          toast({
            title: "Failed to save time entry",
            description: errorMessage,
            duration: 5000,
            className: "border border-red-300",
          })
          
          return
        }
        
        // If response is not OK and status is not -1, throw error
        if (!res.ok) throw new Error(`${res.status}`)
        
        // If status is 1, it means delete was successful - clear the lineID
        if (responseStatus === 1) {
          setWeeklyEntries(prev => prev.map(e => {
            if (e.id === entry.id) {
              return {
                ...e,
                times: {
                  ...e.times,
                  [dayKey]: {
                    ...e.times[dayKey],
                    lineID: undefined
                  }
                }
              }
            }
            return e
          }))
        }
        // If status is greater than 1 (lineID) and we don't have a lineID, update with the returned lineID (for new entries)
        // Note: status = 1 means delete, so we exclude it here
        else if (responseStatus && responseStatus > 1 && !timeEntry.lineID) {
          setWeeklyEntries(prev => prev.map(e => {
            if (e.id === entry.id) {
              return {
                ...e,
                times: {
                  ...e.times,
                  [dayKey]: {
                    ...e.times[dayKey],
                    lineID: responseStatus
                  }
                }
              }
            }
            return e
          }))
        }
      } catch (e) {
        console.error("Failed to autosave entry", e)
      } finally {
        setIsAutosaving(false)
      }
    }, 1000)
  }

  const getDayTotalsMinutes = (dayFull: string) => {
    const dayEntries = getCurrentWeekEntries().filter((entry) => entry.date === dayFull)
    return dayEntries.reduce((sum, e) => sum + e.hours * 60 + e.minutes, 0)
  }

  const getWeekTotalsMinutes = () => {
    return getCurrentWeekEntries().reduce((sum, e) => sum + e.hours * 60 + e.minutes, 0)
  }

  const weekdaysFilled = weekDays
    .filter((day) => !day.isWeekend)
    .every((day) => {
      return getDayHours(day.full) >= 8
    })

  // Calculate week total excluding weekends
  const calculateWeekTotalExcludingWeekends = () => {
    const weekdays = weekDays.filter((d) => !d.isWeekend)
    const totalMinutes = weekdays.reduce((sum, day) => {
      return sum + getDayHours(day.full) * 60
    }, 0)
    return totalMinutes / 60
  }

  const weekTotalHoursExcludingWeekends = calculateWeekTotalExcludingWeekends()

  const today = new Date()

  const updateWeekDays = (weekString: string, preserveSelectedDate: boolean = false) => {
    // Parse week string like "Jul 28 - Aug 03, 2025" (start is Monday)
    const [range, yearStr] = weekString.split(", ")
    const [startStr] = range.split(" - ")
    const [month, day] = startStr.split(" ")

    const monthMap: { [key: string]: number } = {
      Jan: 0, Feb: 1, Mar: 2, Apr: 3, May: 4, Jun: 5,
      Jul: 6, Aug: 7, Sep: 8, Oct: 9, Nov: 10, Dec: 11,
    }

    const year = Number.parseInt(yearStr)
    const monday = new Date(year, monthMap[month], Number.parseInt(day))

    const newWeekDays = [] as any[]
    const dayNames = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"]
    const fullDayNames = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"]
    const monthNames = [
      "January", "February", "March", "April", "May", "June",
      "July", "August", "September", "October", "November", "December",
    ]

    const toISODate = (date: Date) => {
      const y = date.getFullYear()
      const m = (date.getMonth() + 1).toString().padStart(2, "0")
      const d = date.getDate().toString().padStart(2, "0")
      return `${y}-${m}-${d}`
    }

    for (let i = 0; i < 7; i++) {
      const currentDate = new Date(monday)
      currentDate.setDate(monday.getDate() + i)

      const isWeekend = i >= 5
      const isPastOrToday = currentDate <= today

      newWeekDays.push({
        day: dayNames[i],
        date: currentDate.getDate().toString().padStart(2, "0"),
        full: `${fullDayNames[i]}, ${monthNames[currentDate.getMonth()]} ${currentDate.getDate()}`,
        status: isPastOrToday ? (isWeekend ? "optional" : "filled") : "future",
        isWeekend,
        iso: toISODate(currentDate),
      })
    }

    setWeekDays(newWeekDays)
    
    // Only change selected date if not preserving, or if current date not in new week
    if (!preserveSelectedDate) {
      setSelectedDate(newWeekDays[0].full)
    } else {
      // Check if current selectedDate exists in new week
      const dateStillValid = newWeekDays.some(d => d.full === selectedDate)
      if (!dateStillValid) {
        setSelectedDate(newWeekDays[0].full)
      }
      // else keep the current selectedDate
    }
  }

  useEffect(() => {
    if (!currentWeek) return
    updateWeekDays(currentWeek)
  }, [currentWeek])

  const toISODate = (date: Date) => {
    const y = date.getFullYear()
    const m = (date.getMonth() + 1).toString().padStart(2, "0")
    const d = date.getDate().toString().padStart(2, "0")
    return `${y}-${m}-${d}`
  }

  // Helper function to format date as ISO datetime string (e.g., "2025-11-17T00:00:00")
  const toISODateTime = (date: Date, isEndOfDay: boolean = false) => {
    const y = date.getFullYear()
    const m = (date.getMonth() + 1).toString().padStart(2, "0")
    const d = date.getDate().toString().padStart(2, "0")
    if (isEndOfDay) {
      return `${y}-${m}-${d}T23:59:59`
    }
    return `${y}-${m}-${d}T00:00:00`
  }

  // Helper function to get week start (Monday 00:00:00) and end (Sunday 23:59:59) dates
  const getWeekStartAndEndDates = (mondayDate: Date | string) => {
    const monday = typeof mondayDate === 'string' ? new Date(mondayDate) : new Date(mondayDate)
    monday.setHours(0, 0, 0, 0)
    
    const sunday = new Date(monday)
    sunday.setDate(monday.getDate() + 6)
    sunday.setHours(23, 59, 59, 999)
    
    return {
      startDate: toISODateTime(monday, false),
      endDate: toISODateTime(sunday, true)
    }
  }

  // Helper function to check if a week matches the current week from v1
  const checkIfWeekMatchesCurrentWeek = (monday: Date) => {
    if (!v1CurrentWeekStartDate) return false
    const friday = new Date(monday)
    friday.setDate(monday.getDate() + 4)
    return monday.getTime() === v1CurrentWeekStartDate.getTime() && friday.getTime() === v1CurrentWeekEndDate?.getTime()
  }

  const loadWeekEntries = async (monday: Date) => {
    const friday = new Date(monday)
    friday.setDate(monday.getDate() + 4)

    try {
      const res = await fetch(process.env.REACT_APP_API_URL + `/api/timesheet/GetTSbyWeek`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        credentials: "include",
        body: JSON.stringify({
          userID: 0,
          startDate: toISODate(monday),
          endDate: toISODate(friday),
        }),
      })
      if (!res.ok) throw new Error(`${res.status}`)
      const response: { timesheetID?: number; status?: number; lines?: any[] } = await res.json()
      const data: any[] = response.lines ?? []

      // Extract timesheetID and status from root of response
      const weekTimesheetId = response.timesheetID
      if (weekTimesheetId) {
        setSelectedWeekTimesheetId(weekTimesheetId)
        setTimesheetId(weekTimesheetId)
      } else {
        setTimesheetId(null)
        setSelectedWeekTimesheetId(null)
      }
      
      const statusVal = response.status
      setTimesheetStatus(typeof statusVal === "number" ? statusVal : null)

      // Map API data to weeklyEntries structure
      const grouped: { [key: string]: WeeklyTaskEntry } = {}
      
      data.forEach((d) => {
        const dateObj = new Date(d.date)
        const weekday = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"][dateObj.getDay()]
        const monthName = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"][dateObj.getMonth()]
        const label = `${weekday}, ${monthName} ${dateObj.getDate()}`
        
        const engagementID = d.engagementID ?? d.EngagementID ?? 0
        const taskID = d.taskID ?? d.TaskID ?? 0
        const key = `${engagementID}-${taskID}`
        
        if (!grouped[key]) {
          grouped[key] = {
            id: key,
            engagementID: engagementID,
            engagementName: d.engagementName ?? d.EngagementName ?? "",
            taskID: taskID,
            taskName: d.taskName ?? d.TaskName ?? "",
            times: {}
          }
        }
        
        grouped[key].times[label] = {
          hours: d.hours ?? d.Hours ?? 0,
          minutes: d.minutes ?? d.Minutes ?? 0,
          comment: decodeHtmlEntities(d.comment ?? d.Comment ?? ""),
          lineID: d.lineID ?? d.LineID ?? undefined,
        }
      })
      
      setWeeklyEntries(Object.values(grouped))
      
      // Check if this week matches current week and disable button accordingly
      const matchesCurrentWeek = checkIfWeekMatchesCurrentWeek(monday)
      setIsGoToCurrentTSDisabled(matchesCurrentWeek)
      
      // Extract unique engagements from the response to populate dropdown
      const uniqueEngagements = new Map<number, { engagementID: number; title: string }>()
      data.forEach((d) => {
        const engagementID = d.engagementID ?? d.EngagementID ?? 0
        const engagementName = d.engagementName ?? d.EngagementName ?? ""
        if (engagementID > 0 && engagementName && !uniqueEngagements.has(engagementID)) {
          uniqueEngagements.set(engagementID, { engagementID, title: engagementName })
        }
      })
      
      // Get engagement IDs from timesheet data first
      const engIds = new Set(Object.values(grouped).map(e => e.engagementID))
      
      // Load ALL engagements for this week from API FIRST (before setting selectedEngagements)
      // This ensures engagementOptions is populated before we try to render
      let allEngagements: { engagementID: number; title: string }[] = []
      
      try {
        const { startDate, endDate } = getWeekStartAndEndDates(monday)
        const startDateEncoded = encodeURIComponent(startDate)
        const endDateEncoded = encodeURIComponent(endDate)
        const engRes = await fetch(process.env.REACT_APP_API_URL + `/api/Engagement/GetEngagementsByUserAndWeek/${startDateEncoded}/${endDateEncoded}`, { credentials: "include" })
        if (engRes.ok) {
          const engData: { validation: { status: number; message: string }; engagements: any[] } = await engRes.json()
          if (engData.engagements && Array.isArray(engData.engagements)) {
            allEngagements = engData.engagements.map(x => ({ 
              engagementID: x.engagementID, 
              title: x.title ?? String(x.engagementID),
              startDate: x.startDate,
              endDate: x.endDate
            }))
          }
        }
      } catch (e) {
        console.error("Failed to load engagements", e)
      }
      
      // Merge engagements from timesheet data with API response to ensure all are included
      // This matches the behavior of loadCurrentTimesheet which merges them
      const timesheetEngsArray = Array.from(uniqueEngagements.values())
      if (allEngagements.length > 0) {
        // Merge: add timesheet engagements that aren't in API response
        const apiEngIds = new Set(allEngagements.map(e => e.engagementID))
        const toAdd = timesheetEngsArray.filter(e => !apiEngIds.has(e.engagementID))
        allEngagements = [...allEngagements, ...toAdd]
      } else if (timesheetEngsArray.length > 0) {
        // If API failed, use timesheet data
        allEngagements = timesheetEngsArray
      }
      
      // Now set engagementOptions FIRST, then selectedEngagements
      // React batches these updates, but setting engagementOptions first ensures it's available when rendering
      if (allEngagements.length > 0) {
        setEngagementOptions(allEngagements)
      }
      
      // Set selected engagements - React will batch this with the above
      setSelectedEngagements(engIds)
      
      // Auto-expand all engagements that have entries
      setExpandedEngagements(engIds)
      
      setIsViewingSpecificWeek(true)
    } catch (e) {
      console.error("Failed to load week entries", e)
      setWeeklyEntries([])
      setIsViewingSpecificWeek(true)
    }
  }

  const reloadCurrentData = async () => {
    if (isViewingSpecificWeek) {
      try {
        const [range, yearStr] = currentWeek.split(", ")
        const [startStr] = range.split(" - ")
        const [monAbbr, dayStr] = startStr.split(" ")
        const mm: { [k: string]: number } = { Jan: 0, Feb: 1, Mar: 2, Apr: 3, May: 4, Jun: 5, Jul: 6, Aug: 7, Sep: 8, Oct: 9, Nov: 10, Dec: 11 }
        const monday = new Date(Number.parseInt(yearStr), mm[monAbbr], Number.parseInt(dayStr))
        await loadWeekEntries(monday)
      } catch (e) {
        console.error("Failed to reload specific week", e)
        await loadCurrentTimesheet()
      }
    } else {
      await loadCurrentTimesheet()
    }
  }

  const loadCurrentTimesheet = async () => {
    try {
      const res = await fetch(process.env.REACT_APP_API_URL + `/api/timesheet/v1`, { credentials: "include" })
      if (!res.ok) throw new Error(`${res.status}`)
      const payload = await res.json()
      const data = payload?.data
      const lines: any[] = data?.timesheetLines || []

      // Store current week dates from v1 for comparison
      let currentWeekStart: Date | null = null
      let currentWeekEnd: Date | null = null
      if (data?.currentWeekStartDate && data?.currentWeekEndDate) {
        currentWeekStart = new Date(data.currentWeekStartDate)
        currentWeekEnd = new Date(data.currentWeekEndDate)
        const toISO = (d: Date) => `${d.getFullYear()}-${(d.getMonth()+1).toString().padStart(2,'0')}-${d.getDate().toString().padStart(2,'0')}`
        setV1CurrentStartISO(toISO(currentWeekStart))
        setV1CurrentEndISO(toISO(currentWeekEnd))
        setV1CurrentWeekStartDate(currentWeekStart)
        setV1CurrentWeekEndDate(currentWeekEnd)
      }
      
      // Store first timesheet dates to restrict navigation
      if (data?.firstTimesheetStartDate && data?.firstTimesheetEndDate) {
        const firstStart = new Date(data.firstTimesheetStartDate)
        const toISO = (d: Date) => `${d.getFullYear()}-${(d.getMonth()+1).toString().padStart(2,'0')}-${d.getDate().toString().padStart(2,'0')}`
        setFirstTimesheetStartDate(firstStart)
        setFirstTimesheetStartISO(toISO(firstStart))
      }
      setRejectedCount(data?.totalRejectedCount ?? 0)
      setRejectedRanges(Array.isArray(data?.rejectedTimesheetRanges) ? data.rejectedTimesheetRanges : [])
      
      if (data?.startDate && data?.endDate) {
        const start = new Date(data.startDate)
        const end = new Date(data.endDate)
        const monthsAbbr = ["Jan","Feb","Mar","Apr","May","Jun","Jul","Aug","Sep","Oct","Nov","Dec"]
        const wk = `${monthsAbbr[start.getMonth()]} ${start.getDate().toString().padStart(2,'0')} - ${monthsAbbr[end.getMonth()]} ${end.getDate().toString().padStart(2,'0')}, ${start.getFullYear()}`
        setCurrentWeek(wk)
        updateWeekDays(wk, true)  // Pass true to preserve selected date
        
        // Check if displayed week matches current week from v1
        if (currentWeekStart && currentWeekEnd) {
          const datesMatch = start.getTime() === currentWeekStart.getTime() && end.getTime() === currentWeekEnd.getTime()
          setIsGoToCurrentTSDisabled(datesMatch)
        } else {
          setIsGoToCurrentTSDisabled(false)
        }
        
        // Load engagements for this week to populate dropdown
        const { startDate, endDate } = getWeekStartAndEndDates(start)
        const startDateEncoded = encodeURIComponent(startDate)
        const endDateEncoded = encodeURIComponent(endDate)
        fetch(process.env.REACT_APP_API_URL + `/api/Engagement/GetEngagementsByUserAndWeek/${startDateEncoded}/${endDateEncoded}`, { credentials: "include" })
          .then(r => r.ok ? r.json() : Promise.reject(r.status))
          .then((engData: { validation: { status: number; message: string }; engagements: any[] }) => {
            if (engData.engagements && Array.isArray(engData.engagements)) {
              setEngagementOptions(engData.engagements.map(x => ({ 
                engagementID: x.engagementID, 
                title: x.title ?? String(x.engagementID),
                startDate: x.startDate,
                endDate: x.endDate
              })))
            }
          })
          .catch(() => {
            // If API fails, engagements will still be extracted from timesheet lines below
            console.error("Failed to load engagements")
          })
      }
      
      if (data?.timesheetID) setTimesheetId(data.timesheetID)
      if (typeof data?.status === 'number') setTimesheetStatus(data.status)
      setIsViewingSpecificWeek(false)
      
      // Map API data to weeklyEntries structure
      const grouped: { [key: string]: WeeklyTaskEntry } = {}
      
      lines.forEach((d) => {
        const dateObj = new Date(d.date)
        const weekday = ["Sunday","Monday","Tuesday","Wednesday","Thursday","Friday","Saturday"][dateObj.getDay()]
        const monthName = ["January","February","March","April","May","June","July","August","September","October","November","December"][dateObj.getMonth()]
        const label = `${weekday}, ${monthName} ${dateObj.getDate()}`
        
        const engagementID = d.engagementID ?? d.EngagementID ?? 0
        const taskID = d.taskID ?? d.TaskID ?? 0
        const key = `${engagementID}-${taskID}`
        
        if (!grouped[key]) {
          grouped[key] = {
            id: key,
            engagementID: engagementID,
            engagementName: d.engagementName ?? d.EngagementName ?? "",
            taskID: taskID,
            taskName: d.taskName ?? d.TaskName ?? "",
            times: {}
          }
        }
        
        grouped[key].times[label] = {
          hours: d.hours ?? d.Hours ?? 0,
          minutes: d.minutes ?? d.Minutes ?? 0,
          comment: decodeHtmlEntities(d.comment ?? d.Comment ?? ""),
          lineID: d.lineID ?? d.LineID ?? undefined,
        }
      })
      
      setWeeklyEntries(Object.values(grouped))
      
      // Extract unique engagements from the response to populate dropdown
      const uniqueEngagements = new Map<number, { engagementID: number; title: string }>()
      lines.forEach((d) => {
        const engagementID = d.engagementID ?? d.EngagementID ?? 0
        const engagementName = d.engagementName ?? d.EngagementName ?? ""
        if (engagementID > 0 && engagementName && !uniqueEngagements.has(engagementID)) {
          uniqueEngagements.set(engagementID, { engagementID, title: engagementName })
        }
      })
      // Update engagement options with unique engagements from API (merge with existing)
      if (uniqueEngagements.size > 0) {
        setEngagementOptions(prev => {
          const existingIds = new Set(prev.map(e => e.engagementID))
          const toAdd = Array.from(uniqueEngagements.values()).filter(e => !existingIds.has(e.engagementID))
          return [...prev, ...toAdd]
        })
      }
      
      // Set selected engagements
      const engIds = new Set(Object.values(grouped).map(e => e.engagementID))
      setSelectedEngagements(engIds)
      
      // Auto-expand all engagements that have entries
      setExpandedEngagements(engIds)
    } catch (e) {
      console.error("Failed to load current timesheet", e)
      setWeeklyEntries([])
      setIsViewingSpecificWeek(false)
    }
  }

  const handleSaveEntry = async () => {
    if (isSaving) return
    if (newEntry.minutes % 5 !== 0) {
      setWarnMessage("Minutes must be in multiples of 5 (0,5,10,...,55)")
      setShowWarnToast(true)
      setTimeout(()=>setShowWarnToast(false),3000)
      return
    }
    if (newEntry.hours > 12 || (newEntry.hours === 12 && newEntry.minutes > 0)) {
      setWarnMessage("Time cannot exceed 12 hours")
      setShowWarnToast(true)
      setTimeout(()=>setShowWarnToast(false),3000)
      return
    }
    
    const existingMinutes = getDayTotalsMinutes(selectedDate)
    const newEntryMinutes = (newEntry.hours * 60) + newEntry.minutes
    const dayTotalMinutes = existingMinutes + newEntryMinutes
    const dayTotalHours = Math.floor(dayTotalMinutes / 60)
    const dayTotalMinutesRemainder = dayTotalMinutes % 60
    
    if (dayTotalHours > 12 || (dayTotalHours === 12 && dayTotalMinutesRemainder > 0)) {
      setWarnMessage("Daily total hours cannot exceed 12 hours")
      setShowWarnToast(true)
      setTimeout(()=>setShowWarnToast(false),3000)
      return
    }
    const pickedEng = engagementOptions.find(e => e.title === newEntry.engagement)
    const pickedTask = taskOptions.find(t => t.taskName === newEntry.task)
    const day = weekDays.find(d => d.full === selectedDate)
    if (!pickedEng || !pickedTask || !day) return

    const baseMinutes = getDayTotalsMinutes(selectedDate)
    const newMinutes = (newEntry.hours * 60) + newEntry.minutes
    const dayTotal = baseMinutes + newMinutes
    const totalDayHours = Math.floor(dayTotal / 60)
    const totalDayMinutes = dayTotal % 60

    setIsSaving(true)
    try {
      const res = await fetch(process.env.REACT_APP_API_URL + `/api/timesheet/save`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        credentials: "include",
        body: JSON.stringify({
          lineID: null,
          timesheetID: timesheetId ?? 0,
          engagementID: pickedEng.engagementID,
          taskID: pickedTask.taskID,
          hours: newEntry.hours,
          minutes: newEntry.minutes,
          date: `${day.iso}T00:00:00`,
          comment: newEntry.comments,
          totalDayHours,
          totalDayMinutes,
          modUser: 0,
        })
      })

      if (!res.ok) throw new Error(`${res.status}`)
      await reloadCurrentData()
      if (!isViewingSpecificWeek) {
        await loadCurrentTimesheet()
      }
      setNewEntry(createEmptyEntry())
      setIsAddingEntry(false)
    } catch (e) {
      console.error("Failed to save entry", e)
    } finally {
      setIsSaving(false)
    }
  }

  const handleAddEntry = () => {
    if (editingEntry) { 
      setWarnMessage("Add/Edit cannot be done at the same time");
      setShowWarnToast(true);
      setTimeout(()=>setShowWarnToast(false),3000);
      return;
    }
  
    const errors = { engagement: "", task: "", hours: "" };
    let hasError = false;
  
    if (!newEntry.engagement) {
      errors.engagement = "Please add engagement";
      hasError = true;
    }
  
    if (!newEntry.task) {
      errors.task = "Please add task";
      hasError = true;
    }
  
    setAddEntryErrors(errors);
  
    if (hasError) return;
  
    handleSaveEntry();
  };
  

  // Removed automatic engagement loading - engagements will be loaded when needed

  const prevSelectedDateRef = useRef(selectedDate)

  useEffect(() => {
    if (prevSelectedDateRef.current !== selectedDate) {
      if (isAddingEntry) {
        setIsAddingEntry(false)
        setNewEntry(createEmptyEntry())
      }
      prevSelectedDateRef.current = selectedDate
    }
  }, [selectedDate, isAddingEntry])

  useEffect(() => {
    // Disabled API call - using dummy data instead
    const selectedEngagementTitle = editingEntry ? editEntryDraft.engagement : newEntry.engagement
    if (!selectedEngagementTitle) { setTaskOptions([]); return }
    const picked = engagementOptions.find(e => e.title === selectedEngagementTitle)
    if (!picked) { setTaskOptions([]); return }
    
    // fetch(process.env.REACT_APP_API_URL + `/api/Engagement/${picked.engagementID}`, { credentials: "include" })
    //   .then(r => r.ok ? r.json() : Promise.reject(r.status))
    //   .then((list: any[]) => setTaskOptions(list.map(t => ({ taskID: t.taskID, taskName: t.taskName ?? String(t.taskID) }))))
    //   .catch(() => setTaskOptions([]))
    
    // Use dummy tasks instead
    const tasks = dummyTasks[picked.engagementID] || []
    setTaskOptions(tasks.map(t => ({ taskID: t.taskID, taskName: t.taskName })))
  }, [newEntry.engagement, editEntryDraft.engagement, editingEntry, engagementOptions])

  const handleEditEntry = (entry: TimesheetEntry) => {
    if (isAddingEntry) { 
      setWarnMessage("Add/Edit cannot be done at the same time")
      setShowWarnToast(true)
      setTimeout(()=>setShowWarnToast(false),3000)
      return 
    }
    setEditEntryDraft({
      engagement: entry.engagement,
      task: entry.task,
      hours: entry.hours,
      minutes: entry.minutes,
      comments: entry.comments,
    })
    setEditingEntry(entry.id)
    setOriginalEntry(entry)
  }

  const handleUpdateEntry = async () => {
    if (isSaving) return
    if (!editingEntry || !editEntryDraft.engagement || !editEntryDraft.task) return
    if (editEntryDraft.minutes % 5 !== 0) {
      setWarnMessage("Minutes must be in multiples of 5 (0,5,10,...,55)")
      setShowWarnToast(true)
      setTimeout(()=>setShowWarnToast(false),3000)
      return
    }
    if (editEntryDraft.hours > 12 || (editEntryDraft.hours === 12 && editEntryDraft.minutes > 0)) {
      setWarnMessage("Time cannot exceed 12 hours")
      setShowWarnToast(true)
      setTimeout(()=>setShowWarnToast(false),3000)
      return
    }

    const currentEntry = entries.find(e => e.id === editingEntry)
    if (!currentEntry) return

    const existingMinutes = getDayTotalsMinutes(currentEntry.date) - (currentEntry.hours * 60 + currentEntry.minutes)
    const newEntryMinutes = (editEntryDraft.hours * 60) + editEntryDraft.minutes
    const dayTotalMinutes = existingMinutes + newEntryMinutes
    const dayTotalHours = Math.floor(dayTotalMinutes / 60)
    const dayTotalMinutesRemainder = dayTotalMinutes % 60
    
    if (dayTotalHours > 12 || (dayTotalHours === 12 && dayTotalMinutesRemainder > 0)) {
      setWarnMessage("Daily total hours cannot exceed 12 hours")
      setShowWarnToast(true)
      setTimeout(()=>setShowWarnToast(false),3000)
      return
    }

    const pickedEng = engagementOptions.find(e => e.title === editEntryDraft.engagement)
    const pickedTask = taskOptions.find(t => t.taskName === editEntryDraft.task)
    const day = weekDays.find(d => d.full === currentEntry.date)
    if (!pickedEng || !pickedTask || !day) return

    const baseMinutes = getDayTotalsMinutes(currentEntry.date) - (currentEntry.hours * 60 + currentEntry.minutes)
    const newMinutes = (editEntryDraft.hours * 60) + editEntryDraft.minutes
    const dayTotal = baseMinutes + newMinutes
    const totalDayHours = Math.floor(dayTotal / 60)
    const totalDayMinutes = dayTotal % 60

    setIsSaving(true)
    try {
      const res = await fetch(process.env.REACT_APP_API_URL + `/api/timesheet/save`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        credentials: "include",
        body: JSON.stringify({
          lineID: currentEntry.lineID,
          timesheetID: timesheetId ?? 0,
          engagementID: pickedEng.engagementID,
          taskID: pickedTask.taskID,
          hours: editEntryDraft.hours,
          minutes: editEntryDraft.minutes,
          date: `${day.iso}T00:00:00`,
          comment: editEntryDraft.comments,
          totalDayHours,
          totalDayMinutes,
          modUser: 0,
        })
      })

      if (!res.ok) throw new Error(`${res.status}`)
      
      await reloadCurrentData()
      if (!isViewingSpecificWeek) {
        await loadCurrentTimesheet()
      }
      setEditEntryDraft(createEmptyEntry())
      setEditingEntry(null)
      setOriginalEntry(null)
    } catch (e) {
      console.error("Failed to update entry", e)
    } finally {
      setIsSaving(false)
    }
  }

  const handleDeleteEntry = async (id: string) => {
    try {
      const res = await fetch(process.env.REACT_APP_API_URL + `/api/timesheet/${id}`, {
        method: "DELETE",
        credentials: "include"
      })
      
      if (!res.ok) throw new Error(`${res.status}`)
      
      await reloadCurrentData()
    } catch (e) {
      console.error("Failed to delete entry", e)
    }
  }

  const canFillDay = (day: any) => {
    if (day.status === "future") return false
    if (day.isWeekend) {
      return weekdaysFilled || getDayHours(day.full) > 0
    }
    return true
  }

  const getDayStatus = (day: any) => {
    const dayHours = getDayHours(day.full)
    if (day.isWeekend && dayHours === 0) return null
    return dayHours >= 8 ? "complete" : "incomplete"
  }

  const getDayColor = (day: any) => {
    if (selectedDate === day.full) return "bg-blue-100 text-blue-800"

    const dayHours = getDayHours(day.full)
    if (!day.isWeekend && dayHours >= 8)
      return "bg-green-50 text-green-800 hover:bg-green-100"
    if (day.isWeekend && dayHours > 0)
      return "bg-green-50 text-green-800 hover:bg-green-100"
    if (day.status === "future")
      return "bg-gray-100 text-gray-400 cursor-not-allowed"
    if (day.isWeekend)
      return "bg-gray-100 text-gray-400"

    return "bg-gray-100 text-gray-600 hover:bg-gray-200"
  }

  const handleSubmitTimesheet = () => {
    // Check if all weekdays have at least 8 hours using weeklyEntries
    const weekdays = weekDays.filter((d) => !d.isWeekend)
    const anyWeekdayUnderMin = weekdays.some((d) => {
      const dayHours = getDayHours(d.full)
      return dayHours < 8
    })
    
    if (anyWeekdayUnderMin) {
      setWarnMessage("Please fill min daily hours (8 hours per day).")
      setShowWarnToast(true)
      setTimeout(() => setShowWarnToast(false), 3000)
      return
    }
    
    // Also check if total hours (excluding weekends) is at least 40
    if (weekTotalHoursExcludingWeekends < 40) {
      setWarnMessage("Please fill minimum 40 hours for the week (excluding weekends).")
      setShowWarnToast(true)
      setTimeout(() => setShowWarnToast(false), 3000)
      return
    }
    
    setIsSubmitOpen(true)
  }

  const doSubmitTimesheet = async () => {
    try {
      const totalWeekMin = getWeekTotalsMinutes()
      const hoursTotal = Math.floor(totalWeekMin / 60)
      const minutesTotal = totalWeekMin % 60
      const res = await fetch(process.env.REACT_APP_API_URL + `/api/timesheet/Submit`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        credentials: "include",
        body: JSON.stringify({
          timesheetID: timesheetId ?? 0,
          userID: 0,
          hoursTotal,
          minutesTotal,
          submissionComment: submitComment,
        })
      })
      if (!res.ok) throw new Error(`${res.status}`)
      
      setIsSubmitOpen(false)
      setSubmitComment("")
      setSuccessMessage("Timesheet Submitted Successfully")
      setShowSuccessToast(true)
      setTimeout(() => setShowSuccessToast(false), 3000)

      await new Promise(r => setTimeout(r, 800))
      try {
        const v1Res = await fetch(process.env.REACT_APP_API_URL + `/api/timesheet/v1`, { credentials: "include" })
        if (v1Res.ok) {
          const p = await v1Res.json()
          const d = p?.data
          if (d?.currentWeekStartDate && d?.currentWeekEndDate) {
            const monday = new Date(d.currentWeekStartDate)
            const friday = new Date(d.currentWeekEndDate)
            await loadWeekEntries(monday)
            const monthsAbbr = ["Jan","Feb","Mar","Apr","May","Jun","Jul","Aug","Sep","Oct","Nov","Dec"]
            const wk = `${monthsAbbr[monday.getMonth()]} ${monday.getDate().toString().padStart(2,'0')} - ${monthsAbbr[friday.getMonth()]} ${friday.getDate().toString().padStart(2,'0')}, ${monday.getFullYear()}`
            setCurrentWeek(wk)
            updateWeekDays(wk)
            setIsViewingSpecificWeek(true)
          } else {
            setIsViewingSpecificWeek(false)
            await loadCurrentTimesheet()
          }
        } else {
          setIsViewingSpecificWeek(false)
          await loadCurrentTimesheet()
        }
      } catch {
        setIsViewingSpecificWeek(false)
        await loadCurrentTimesheet()
      }
      await loadCurrentTimesheet()
    } catch (e) {
      console.error("Failed to submit timesheet", e)
    }
  }

  const handleBulkSubmit = (bulkEntries: any[], selectedDays: string[]) => {
    const newEntries: TimesheetEntry[] = []

    selectedDays.forEach((dayKey) => {
      const dayData = weekDays.find((d) => d.day === dayKey)
      if (dayData) {
        bulkEntries.forEach((bulkEntry) => {
          newEntries.push({
            lineID: 0,
            id: `${Date.now()}-${Math.random()}`,
            engagement: bulkEntry.engagement,
            task: bulkEntry.task,
            hours: bulkEntry.hours,
            minutes: bulkEntry.minutes,
            comments: bulkEntry.comments,
            date: dayData.full,
          })
        })
      }
    })

    setEntries([...entries, ...newEntries])
  }

  useEffect(() => {
    loadCurrentTimesheet()
    
    // Cleanup autosave timeout on unmount
    return () => {
      if (autosaveTimeoutRef.current) {
        clearTimeout(autosaveTimeoutRef.current)
      }
    }
  }, [])

  // Transformation logic removed - we now load directly into weeklyEntries from APIs

  // Load engagement options for the week
  useEffect(() => {
    // Disabled API call - using dummy data instead
    // if (weekDays.length === 0) return
    // const monday = weekDays.find(d => d.day === "Mon")
    // if (!monday || !monday.iso) return
    
    // const { startDate, endDate } = getWeekStartAndEndDates(monday.iso)
    // const startDateEncoded = encodeURIComponent(startDate)
    // const endDateEncoded = encodeURIComponent(endDate)
    // fetch(process.env.REACT_APP_API_URL + `/api/Engagement/GetEngagementsByUserAndWeek/${startDateEncoded}/${endDateEncoded}`, { credentials: "include" })
    //   .then(r => r.ok ? r.json() : Promise.reject(r.status))
    //   .then((engData: { validation: { status: number; message: string }; engagements: any[] }) => {
    //     if (engData.engagements && Array.isArray(engData.engagements)) {
    //       setEngagementOptions(engData.engagements.map(x => ({ engagementID: x.engagementID, title: x.title ?? String(x.engagementID) })))
    //     }
    //   })
    //   .catch(() => setEngagementOptions([]))
    
    // Use dummy engagements instead
    setEngagementOptions(dummyEngagements)
  }, [weekDays])

  const getLimitedText = (value: string) => {
    if (!sidebarOpen) return value
    if (value.length <= TEXT_TRUNCATE_LIMIT) return value
    return `${value.slice(0, TEXT_TRUNCATE_LIMIT)}…`
  }

  const shouldShowInfoTooltip = (value: string) =>
    Boolean(sidebarOpen && value.length > TEXT_TRUNCATE_LIMIT)

  const renderInfoCell = (value: string, label: string, baseClass: string) => {
    const hasValue = value?.trim().length > 0
    const textToRender = hasValue ? getLimitedText(value) : "-"
    const showTooltip = hasValue && shouldShowInfoTooltip(value)
    const content = (
      <div className={`flex items-center ${baseClass} ${sidebarOpen ? "truncate" : ""} ${showTooltip ? "cursor-default" : ""}`}>
        {textToRender}
      </div>
    )

    if (!showTooltip) {
      return content
    }

    return (
      <Tooltip>
        <TooltipTrigger asChild>{content}</TooltipTrigger>
        <TooltipContent side="top" className="max-w-xs bg-gray-900 text-white">
          <p className="text-sm font-semibold">Do you know?</p>
          <p className="text-sm">{`${label}: ${value}`}</p>
        </TooltipContent>
      </Tooltip>
    )
  }

  return (
    <TooltipProvider delayDuration={300}>
      <div className={`p-3 sm:p-6 space-y-4 sm:space-y-6 text-gray-900 bg-gray-50`}>
        {/* Nags Section */}
        <div className="space-y-2">
          {showNag1 && rejectedCount > 0 && (
            <div className="flex flex-col sm:flex-row items-start sm:items-center justify-between bg-red-100 border border-red-300 rounded-lg p-3 gap-2">
              <div className="text-sm text-red-800 pr-2">
                {rejectedCount > 0 ? (
                  <span>
                    You have {rejectedCount} rejected timesheets:
                    {rejectedRanges.map((r, idx) => {
                      const s = new Date(r.startDate)
                      const e = new Date(r.endDate)
                      const months = ["Jan","Feb","Mar","Apr","May","Jun","Jul","Aug","Sep","Oct","Nov","Dec"]
                      const label = `${months[s.getMonth()]} '${String(s.getFullYear()).slice(-2)} (${s.getDate()}-${e.getDate()})`
                      return (
                        <button
                          key={r.timesheetID}
                          className="underline text-blue-700 hover:text-blue-900 ml-1"
                          onClick={async () => {
                            try {
                              const monday = new Date(r.startDate)
                              const friday = new Date(r.endDate)
                              
                              // Set week and update days FIRST, then load entries
                              // This ensures the week context is set before loading data
                              const monthsAbbr = ["Jan","Feb","Mar","Apr","May","Jun","Jul","Aug","Sep","Oct","Nov","Dec"]
                              const wk = `${monthsAbbr[monday.getMonth()]} ${monday.getDate().toString().padStart(2,'0')} - ${monthsAbbr[friday.getMonth()]} ${friday.getDate().toString().padStart(2,'0')}, ${monday.getFullYear()}`
                              setCurrentWeek(wk)
                              updateWeekDays(wk)
                              
                              // Then call GetTSbyWeek API to load the data
                              await loadWeekEntries(monday)
                              
                              // Ensure we're viewing specific week
                              setIsViewingSpecificWeek(true)
                            } catch (e) {
                              console.error("Failed to load rejected timesheet", e)
                            }
                          }}
                        >
                          {label}{idx < rejectedRanges.length - 1 ? ',' : ''}
                        </button>
                      )
                    })}
                  </span>
                ) : (
                  <span>No rejected timesheets.</span>
                )}
              </div>
              <div className="flex items-center gap-2 flex-shrink-0">
                <X
                  className="h-4 w-4 cursor-pointer text-gray-500"
                  onClick={() => setShowNag1(false)}
                />
              </div>
            </div>
          )}

          {showPopup && (
            <div
              style={{
                position: "fixed",
                top: "20px",
                right: "20px",
                backgroundColor: "#708090",
                color: "white",
                padding: "10px 20px",
                borderRadius: "8px",
                boxShadow: "0px 4px 8px rgba(0,0,0,0.2)",
                zIndex: 1000,
                height: "50px",
                width: "240px",
                textAlign: "center",
              }}
            >
              Notified Successfully
            </div>
          )}
        </div>

        {/* Combined Week Navigation and Timesheet Table */}
        <Card className={`bg-white border-gray-200`}>
          <CardHeader className="px-3 sm:px-6">
            <div className="flex items-center gap-4 mb-4">
              <div className="flex items-center gap-2">
                <div className="w-6 h-6 rounded flex items-center justify-center">
                  <Clock className="h-6 w-6 text-blue-600" />
                </div>
                <h1 className={`text-lg sm:text-xl font-semibold text-gray-800`}>Add/View Timesheet</h1>
              </div>
              <Dialog open={isGuidelinesOpen} onOpenChange={setIsGuidelinesOpen}>
                <DialogTrigger asChild>
                  <Button
                    variant="ghost"
                    className="flex items-center gap-2 p-0 h-auto text-blue-600 hover:text-blue-700"
                  >
                    <Info className="w-4 h-4" />
                    <span className="font-medium text-sm sm:text-base">Timesheet Guidelines</span>
                    <ChevronDown className="w-4 h-4" />
                  </Button>
                </DialogTrigger>
                <DialogContent className="max-w-md bg-white">
                  <DialogHeader>
                    <DialogTitle className="text-gray-900">Timesheet Guidelines</DialogTitle>
                  </DialogHeader>
                  <div className={`p-3 sm:p-4 rounded-lg border bg-blue-50 border-blue-200 text-blue-800`}>
                    <ul className="space-y-1 sm:space-y-2 text-xs sm:text-sm">
                      <li>• Working days: Monday to Friday (5 days per week)</li>
                      <li>• Minimum working hours: 8 hours per day, 40 hours per week</li>
                      <li>• Saturday and Sunday are optional working days</li>
                      <li>• Weekend entries are only available after completing all weekday timesheets</li>
                      <li>• Fill previous week timesheets before accessing future weeks</li>
                      <li>• All entries must include engagement, task, and time details</li>
                    </ul>
                  </div>
                </DialogContent>
              </Dialog>
            </div>

            {/* All controls in one line */}
            <div className="flex flex-wrap items-center gap-2 mb-4">
              <Button
                variant="outline"
                size="sm"
                className="font-medium bg-white"
                disabled={(() => {
                  // Disable if navigating would go before first timesheet start date
                  if (!currentWeek || !firstTimesheetStartDate) return false
                  try {
                    const [range, yearStr] = currentWeek.split(", ")
                    const [startStr] = range.split(" - ")
                    const monthsAbbr: Record<string, number> = { Jan:0, Feb:1, Mar:2, Apr:3, May:4, Jun:5, Jul:6, Aug:7, Sep:8, Oct:9, Nov:10, Dec:11 }
                    const [monAbbr, dayStr] = startStr.split(" ")
                    const currentMonday = new Date(Number.parseInt(yearStr), monthsAbbr[monAbbr], Number.parseInt(dayStr))
                    const previousMonday = new Date(currentMonday)
                    previousMonday.setDate(currentMonday.getDate() - 7)
                    // Disable if previous week would be before first timesheet start date
                    return previousMonday < firstTimesheetStartDate
                  } catch {
                    return false
                  }
                })()}
                onClick={() => {
                  // Navigate to previous week
                  if (!currentWeek) return
                  try {
                    const [range, yearStr] = currentWeek.split(", ")
                    const [startStr] = range.split(" - ")
                    const monthsAbbr: Record<string, number> = { Jan:0, Feb:1, Mar:2, Apr:3, May:4, Jun:5, Jul:6, Aug:7, Sep:8, Oct:9, Nov:10, Dec:11 }
                    const [monAbbr, dayStr] = startStr.split(" ")
                    const monday = new Date(Number.parseInt(yearStr), monthsAbbr[monAbbr], Number.parseInt(dayStr))
                    monday.setDate(monday.getDate() - 7)
                    const friday = new Date(monday)
                    friday.setDate(monday.getDate() + 4)
                    const months = ["Jan","Feb","Mar","Apr","May","Jun","Jul","Aug","Sep","Oct","Nov","Dec"]
                    const wk = `${months[monday.getMonth()]} ${monday.getDate().toString().padStart(2,'0')} - ${months[friday.getMonth()]} ${friday.getDate().toString().padStart(2,'0')}, ${monday.getFullYear()}`
                    setCurrentWeek(wk)
                    updateWeekDays(wk)
                    loadWeekEntries(monday)
                    // Check if this week matches current week
                    const matchesCurrentWeek = checkIfWeekMatchesCurrentWeek(monday)
                    setIsGoToCurrentTSDisabled(matchesCurrentWeek)
                  } catch (e) {
                    console.error("Failed to navigate to previous week", e)
                  }
                }}
              >
                &lt;
              </Button>
              <Button
                variant="outline"
                className="font-medium bg-white text-sm"
                onClick={() => setIsWeekSelectorOpen(true)}
              >
                <Calendar className="w-4 h-4 mr-2" />
                {currentWeek || "Select Week"}
              </Button>
              <Button
                variant="outline"
                size="sm"
                className="font-medium bg-white"
                disabled={isGoToCurrentTSDisabled}
                onClick={() => {
                  // Navigate to next week
                  if (!currentWeek) return
                  try {
                    const [range, yearStr] = currentWeek.split(", ")
                    const [startStr] = range.split(" - ")
                    const monthsAbbr: Record<string, number> = { Jan:0, Feb:1, Mar:2, Apr:3, May:4, Jun:5, Jul:6, Aug:7, Sep:8, Oct:9, Nov:10, Dec:11 }
                    const [monAbbr, dayStr] = startStr.split(" ")
                    const monday = new Date(Number.parseInt(yearStr), monthsAbbr[monAbbr], Number.parseInt(dayStr))
                    monday.setDate(monday.getDate() + 7)
                    const friday = new Date(monday)
                    friday.setDate(monday.getDate() + 4)
                    const months = ["Jan","Feb","Mar","Apr","May","Jun","Jul","Aug","Sep","Oct","Nov","Dec"]
                    const wk = `${months[monday.getMonth()]} ${monday.getDate().toString().padStart(2,'0')} - ${months[friday.getMonth()]} ${friday.getDate().toString().padStart(2,'0')}, ${monday.getFullYear()}`
                    setCurrentWeek(wk)
                    updateWeekDays(wk)
                    loadWeekEntries(monday)
                    // Check if this week matches current week
                    const matchesCurrentWeek = checkIfWeekMatchesCurrentWeek(monday)
                    setIsGoToCurrentTSDisabled(matchesCurrentWeek)
                  } catch (e) {
                    console.error("Failed to navigate to next week", e)
                  }
                }}
              >
                &gt;
              </Button>
                <Button
                  variant="outline"
                  className="font-medium bg-white text-sm"
                  disabled={isGoToCurrentTSDisabled}
                  onClick={async () => {
                    setIsGoToCurrentTSDisabled(true)
                    try {
                      // Use the stored currentWeekStartDate and currentWeekEndDate from page load
                      // No need to call v1 API again - we already have this data
                      if (v1CurrentWeekStartDate && v1CurrentWeekEndDate) {
                        const monday = new Date(v1CurrentWeekStartDate)
                        const friday = new Date(v1CurrentWeekEndDate)
                        
                        // Set week and update days FIRST, then load entries
                        // This ensures the week context is set before loading data
                        const monthsAbbr = ["Jan","Feb","Mar","Apr","May","Jun","Jul","Aug","Sep","Oct","Nov","Dec"]
                        const wk = `${monthsAbbr[monday.getMonth()]} ${monday.getDate().toString().padStart(2,'0')} - ${monthsAbbr[friday.getMonth()]} ${friday.getDate().toString().padStart(2,'0')}, ${monday.getFullYear()}`
                        setCurrentWeek(wk)
                        updateWeekDays(wk)
                        
                        // Then call GetTSbyWeek API with the stored dates
                        await loadWeekEntries(monday)
                        
                        // Ensure we're viewing specific week (loadWeekEntries also sets this, but being explicit)
                        setIsViewingSpecificWeek(true)
                      } else {
                        // Fallback: if dates aren't stored, call v1 API (shouldn't happen normally)
                        const v1Res = await fetch(process.env.REACT_APP_API_URL + `/api/timesheet/v1`, { credentials: "include" })
                        if (!v1Res.ok) throw new Error(`v1 API failed: ${v1Res.status}`)
                        const v1Payload = await v1Res.json()
                        const v1Data = v1Payload?.data
                        
                        if (v1Data?.currentWeekStartDate && v1Data?.currentWeekEndDate) {
                          const monday = new Date(v1Data.currentWeekStartDate)
                          const friday = new Date(v1Data.currentWeekEndDate)
                          
                          // Set week and update days FIRST, then load entries
                          const monthsAbbr = ["Jan","Feb","Mar","Apr","May","Jun","Jul","Aug","Sep","Oct","Nov","Dec"]
                          const wk = `${monthsAbbr[monday.getMonth()]} ${monday.getDate().toString().padStart(2,'0')} - ${monthsAbbr[friday.getMonth()]} ${friday.getDate().toString().padStart(2,'0')}, ${monday.getFullYear()}`
                          setCurrentWeek(wk)
                          updateWeekDays(wk)
                          
                          // Then call GetTSbyWeek API
                          await loadWeekEntries(monday)
                          
                          setIsViewingSpecificWeek(true)
                        } else {
                          throw new Error("No current week dates found")
                        }
                      }
                    } catch (e) {
                      console.error("Failed to load current timesheet", e)
                      setWarnMessage("Failed to load current timesheet. Please try again.")
                      setShowWarnToast(true)
                      setTimeout(() => setShowWarnToast(false), 3000)
                      setIsGoToCurrentTSDisabled(false) // Re-enable on error
                    }
                  }}
                >
                  <Clock className="w-4 h-4 mr-2" />
                  Go To Current TS
                </Button>
                <Button
                  variant="outline"
                  className="font-medium bg-white text-sm"
                  disabled={!isViewingCurrentTSWeek() || !timesheetId}
                  onClick={async () => {
                    // Copy Previous Week copies data FROM previous week TO current TS
                    // So button should only be enabled when viewing CURRENT TS week (where data goes TO)
                    // Disabled when viewing OLD TS week (where data comes FROM)
                    if (!timesheetId) {
                      setWarnMessage("Please create a timesheet first")
                      setShowWarnToast(true)
                      setTimeout(() => setShowWarnToast(false), 3000)
                      return
                    }
                    
                    // Only allow copy when viewing current TS week (matches v1 currentWeekStartDate/EndDate)
                    if (!isViewingCurrentTSWeek()) {
                      setWarnMessage("Copy Previous Week is only available when viewing current timesheet")
                      setShowWarnToast(true)
                      setTimeout(() => setShowWarnToast(false), 3000)
                      return
                    }
                    
                    try {
                      setIsAutosaving(true)
                      const res = await fetch(process.env.REACT_APP_API_URL + `/api/timesheet/copy-previous-week`, {
                        method: "POST",
                        headers: { "Content-Type": "application/json" },
                        credentials: "include",
                        body: JSON.stringify({
                          timesheetID: timesheetId
                        })
                      })
                      
                      if (!res.ok) {
                        // If API returns error, it might mean no previous week exists
                        if (res.status === 404 || res.status === 400) {
                          setWarnMessage("No previous timesheet available")
                          setShowWarnToast(true)
                          setTimeout(() => setShowWarnToast(false), 3000)
                          setIsAutosaving(false)
                          return
                        }
                        throw new Error(`${res.status}`)
                      }
                      
                      const data: any[] = await res.json()
                      
                      if (!data || data.length === 0) {
                        setWarnMessage("No previous timesheet available")
                        setShowWarnToast(true)
                        setTimeout(() => setShowWarnToast(false), 3000)
                        setIsAutosaving(false)
                        return
                      }
                      
                      // Map API data to weeklyEntries structure
                      const grouped: { [key: string]: WeeklyTaskEntry } = {}
                      
                      data.forEach((d) => {
                        const dateObj = new Date(d.date)
                        const weekday = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"][dateObj.getDay()]
                        const monthName = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"][dateObj.getMonth()]
                        const label = `${weekday}, ${monthName} ${dateObj.getDate()}`
                        
                        const engagementID = d.engagementID ?? d.EngagementID ?? 0
                        const taskID = d.taskID ?? d.TaskID ?? 0
                        const key = `${engagementID}-${taskID}`
                        
                        if (!grouped[key]) {
                          grouped[key] = {
                            id: key,
                            engagementID: engagementID,
                            engagementName: "", // Will be populated from existing entries or API
                            taskID: taskID,
                            taskName: "", // Will be populated from existing entries or API
                            times: {}
                          }
                        }
                        
                        grouped[key].times[label] = {
                          hours: d.hours ?? d.Hours ?? 0,
                          minutes: d.minutes ?? d.Minutes ?? 0,
                          comment: decodeHtmlEntities(d.comment ?? d.Comment ?? ""),
                          lineID: d.lineID ?? d.LineID ?? undefined,
                        }
                      })
                      
                      // Merge with existing entries to preserve engagement/task names
                      setWeeklyEntries(prev => {
                        const updated = Object.values(grouped).map(newEntry => {
                          // Try to find existing entry with same engagementID and taskID
                          const existing = prev.find(e => e.engagementID === newEntry.engagementID && e.taskID === newEntry.taskID)
                          if (existing) {
                            // Merge times, keeping existing names
                            return {
                              ...newEntry,
                              engagementName: existing.engagementName,
                              taskName: existing.taskName,
                              times: { ...existing.times, ...newEntry.times }
                            }
                          }
                          return newEntry
                        })
                        
                        // Add entries that don't exist in new data but exist in prev
                        const newKeys = new Set(Object.keys(grouped))
                        prev.forEach(existing => {
                          const key = `${existing.engagementID}-${existing.taskID}`
                          if (!newKeys.has(key)) {
                            updated.push(existing)
                          }
                        })
                        
                        return updated
                      })
                      
                      // Update selected engagements
                      const engIds = new Set(Object.values(grouped).map(e => e.engagementID))
                      setSelectedEngagements(prev => {
                        const combined = new Set(prev)
                        engIds.forEach(id => combined.add(id))
                        return combined
                      })
                      
                      // Auto-expand all engagements that have entries
                      setExpandedEngagements(prev => {
                        const combined = new Set(prev)
                        engIds.forEach(id => combined.add(id))
                        return combined
                      })
                      
                      // Reload current week data to get engagement and task names
                      await reloadCurrentData()
                      
                      setSuccessMessage("Previous week data copied successfully")
                      setShowSuccessToast(true)
                      setTimeout(() => setShowSuccessToast(false), 3000)
                    } catch (e) {
                      console.error("Failed to copy previous week", e)
                      setWarnMessage("Failed to copy previous week. Please try again.")
                      setShowWarnToast(true)
                      setTimeout(() => setShowWarnToast(false), 3000)
                    } finally {
                      setIsAutosaving(false)
                    }
                  }}
                >
                  <Clock className="w-4 h-4 mr-2" />
                  Copy Previous Week
                </Button>
              <div className="flex items-center gap-2">
                <label htmlFor="weekend-toggle" className="text-sm text-gray-600 cursor-pointer">
                  Show Weekend
                </label>
                <Switch
                  id="weekend-toggle"
                  checked={showWeekend}
                  onCheckedChange={setShowWeekend}
                />
              </div>
              <div className="text-sm ml-auto">
                <span className={"text-gray-600"}>Submitted Hours: </span>
                <span className="font-semibold text-green-600 bg-green-100 px-2 py-1 rounded-full">{formatWeeklyHours(weekTotalHours)}</span>
                <span className={`ml-2 text-gray-600`}>Required: 40h</span>
              </div>
              <Select
                value=""
                disabled={timesheetStatus === 2 || timesheetStatus === 3}
                onOpenChange={(open) => {
                  // Load engagements when dropdown opens using week start and end dates
                  if (open && weekDays.length > 0 && (timesheetStatus === 1 || timesheetStatus === 4 || timesheetStatus === null)) {
                    const monday = weekDays.find(d => d.day === "Mon")
                    if (monday && monday.iso) {
                      const { startDate, endDate } = getWeekStartAndEndDates(monday.iso)
                      const startDateEncoded = encodeURIComponent(startDate)
                      const endDateEncoded = encodeURIComponent(endDate)
                      fetch(process.env.REACT_APP_API_URL + `/api/Engagement/GetEngagementsByUserAndWeek/${startDateEncoded}/${endDateEncoded}`, { credentials: "include" })
                        .then(r => r.ok ? r.json() : Promise.reject(r.status))
                        .then((engData: { validation: { status: number; message: string }; engagements: any[] }) => {
                          if (engData.engagements && Array.isArray(engData.engagements)) {
                            setEngagementOptions(engData.engagements.map(x => ({ 
                              engagementID: x.engagementID, 
                              title: x.title ?? String(x.engagementID),
                              startDate: x.startDate,
                              endDate: x.endDate
                            })))
                          }
                        })
                        .catch(() => {
                          // Keep existing engagements on error
                          console.error("Failed to load engagements")
                        })
                    }
                  }
                }}
                onValueChange={(value) => {
                  if (timesheetStatus === 2 || timesheetStatus === 3) return
                  const engId = Number.parseInt(value)
                  let eng = engagementOptions.find(e => e.engagementID === engId)
                  
                  // If engagement not found in options, try to get it from the select item
                  if (!eng) {
                    // This shouldn't happen if dropdown loaded correctly, but add as fallback
                    console.warn("Engagement not found in options, adding placeholder")
                    eng = { engagementID: engId, title: `Engagement ${engId}` }
                    setEngagementOptions(prev => {
                      if (!prev.find(e => e.engagementID === engId)) {
                        return [...prev, eng!]
                      }
                      return prev
                    })
                  }
                  
                  // Add engagement to selected engagements
                  setSelectedEngagements(prev => {
                    const newSet = new Set(prev)
                    newSet.add(engId)
                    return newSet
                  })
                  
                  // Expand this engagement automatically
                  const newExpanded = new Set(expandedEngagements)
                  newExpanded.add(engId)
                  setExpandedEngagements(newExpanded)
                  
                  // Automatically add a task row with dropdown open
                  setAddingEngagementId(engId)
                  setTaskSelectOpen(true)
                  
                  // Load tasks for this engagement via API
                  fetch(process.env.REACT_APP_API_URL + `/api/Engagement/${engId}`, { credentials: "include" })
                    .then(r => r.ok ? r.json() : Promise.reject(r.status))
                    .then((list: any[]) => {
                      setTaskOptions(list.map(t => ({ taskID: t.taskID, taskName: t.taskName ?? String(t.taskID) })))
                    })
                    .catch(() => setTaskOptions([]))
                  
                  // Reset the select value by forcing re-render
                  // The Select component should reset when value is empty string
                }}
              >
                <SelectTrigger className="bg-white w-[200px]" disabled={timesheetStatus === 2 || timesheetStatus === 3}>
                  <SelectValue placeholder="+ Add Engagement" />
                </SelectTrigger>
                <SelectContent className="bg-white max-h-60 overflow-y-auto z-[60]">
                  {engagementOptions
                    .filter(e => !selectedEngagements.has(e.engagementID))
                    .map((e) => (
                      <SelectItem key={e.engagementID} value={e.engagementID.toString()} className="hover:bg-gray-100">
                        {e.title}
                      </SelectItem>
                    ))}
                </SelectContent>
              </Select>
            </div>
          </CardHeader>
          <CardContent className="px-3 sm:px-6">
            <div className="space-y-4">
              <div className="overflow-x-auto">
                <div className="min-w-[900px]">
                  {/* Table Header */}
                  <div className="grid gap-2 text-sm font-semibold border-b-2 pb-2 text-white bg-blue-400 rounded-t-lg px-4 py-3"
                       style={{ gridTemplateColumns: `2fr repeat(${weekDays.filter(d => !d.isWeekend || showWeekend).length}, 1fr) 1.2fr` }}>
                    <div className="flex items-center">ENGAGEMENT / TASK</div>
                    {weekDays.filter(d => !d.isWeekend || showWeekend).map((day) => (
                      <div key={day.day} className="text-center flex items-center justify-center">
                        {day.day.toUpperCase()} {day.date}
                      </div>
                    ))}
                    <div className="text-center flex items-center justify-center">TOTAL</div>
                  </div>

                  {/* Engagement/Task Rows */}
                  {selectedEngagements.size === 0 ? (
                    <div className="text-center py-8 text-gray-500">
                      <Clock className="w-12 h-12 mx-auto mb-3 text-gray-300" />
                      <p>No entries for this week</p>
                      <p className="text-sm">Select an engagement to get started</p>
                    </div>
                  ) : (
                    <div className="space-y-0">
                      {Array.from(selectedEngagements).map((engId) => {
                        const eng = engagementOptions.find(e => e.engagementID === engId)
                        if (!eng) return null
                        
                        // Get tasks for this engagement
                        const engTasks = weeklyEntries.filter(e => e.engagementID === engId)
                        const engData = {
                          engagementID: engId,
                          engagementName: eng.title,
                          tasks: engTasks
                        }
                        const isExpanded = expandedEngagements.has(engData.engagementID)
                        const engTotal = engData.tasks.reduce((sum, task) => {
                          const taskTotal = Object.values(task.times).reduce((tSum, time) => tSum + time.hours * 60 + time.minutes, 0)
                          return sum + taskTotal
                        }, 0)
                        const engHours = Math.floor(engTotal / 60)
                        const engMins = engTotal % 60

                        return (
                          <div key={engId} className="border-b border-gray-200">
                            {/* Engagement Row */}
                            <div className="grid gap-2 items-center py-2 px-4 hover:bg-gray-50"
                                 style={{ gridTemplateColumns: `2fr repeat(${weekDays.filter(d => !d.isWeekend || showWeekend).length}, 1fr) 1.2fr` }}>
                              <div className="flex items-center gap-2">
                                <button
                                  onClick={() => {
                                    const newExpanded = new Set(expandedEngagements)
                                    if (isExpanded) {
                                      newExpanded.delete(engData.engagementID)
                                    } else {
                                      newExpanded.add(engData.engagementID)
                                    }
                                    setExpandedEngagements(newExpanded)
                                  }}
                                  className="p-1 hover:bg-gray-200 rounded"
                                >
                                  {isExpanded ? (
                                    <ChevronDown className="w-4 h-4 text-gray-600" />
                                  ) : (
                                    <ChevronRight className="w-4 h-4 text-gray-600" />
                                  )}
                                </button>
                                <span className="font-medium text-gray-800">{engData.engagementName}</span>
                                {isExpanded && addingEngagementId !== engData.engagementID && (timesheetStatus === 1 || timesheetStatus === 4 || timesheetStatus === null) && (
                                  <button
                                    onClick={() => {
                                      setAddingEngagementId(engData.engagementID)
                                      setTaskSelectOpen(true)
                                      // Load tasks for this engagement via API
                                      fetch(process.env.REACT_APP_API_URL + `/api/Engagement/${engData.engagementID}`, { credentials: "include" })
                                        .then(r => r.ok ? r.json() : Promise.reject(r.status))
                                        .then((list: any[]) => {
                                          setTaskOptions(list.map(t => ({ taskID: t.taskID, taskName: t.taskName ?? String(t.taskID) })))
                                        })
                                        .catch(() => setTaskOptions([]))
                                    }}
                                    className="ml-2 p-1 border-2 border-blue-500 bg-blue-50 text-blue-600 rounded hover:bg-blue-100 transition-colors flex items-center justify-center"
                                    title="Add Task"
                                  >
                                    <Plus className="w-3 h-3" />
                                  </button>
                                )}
                              </div>
                              {weekDays.filter(d => !d.isWeekend || showWeekend).map((day) => (
                                <div key={day.day} className="text-center text-gray-600">-</div>
                              ))}
                              <div className="text-center font-medium text-gray-800 flex items-center justify-center gap-2">
                                <span>{engHours > 0 || engMins > 0 ? `${engHours}h ${engMins}m` : '-'}</span>
                                <button
                                  onClick={() => {
                                    setItemToDelete({ type: 'engagement', id: engId, name: engData.engagementName, engagementID: engId })
                                    setDeleteConfirmOpen(true)
                                  }}
                                  disabled={timesheetStatus === 2 || timesheetStatus === 3}
                                  className={`text-red-600 hover:text-red-700 ${(timesheetStatus === 2 || timesheetStatus === 3) ? "opacity-50 cursor-not-allowed" : ""}`}
                                  title="Remove engagement"
                                >
                                  <Trash2 className="w-4 h-4" />
                                </button>
                              </div>
                            </div>

                            {/* Task Rows */}
                            {isExpanded && engData.tasks.map((task) => {
                              const taskTotal = Object.values(task.times).reduce((sum, time) => sum + time.hours * 60 + time.minutes, 0)
                              const taskHours = Math.floor(taskTotal / 60)
                              const taskMins = taskTotal % 60

                              return (
                                <div key={task.id} className="grid gap-2 items-center py-2 px-4 bg-gray-50 border-t border-gray-100"
                                     style={{ gridTemplateColumns: `2fr repeat(${weekDays.filter(d => !d.isWeekend || showWeekend).length}, 1fr) 1.2fr` }}>
                                  <div className="flex items-center gap-2 pl-10">
                                    <span className="text-gray-700">{task.taskName}</span>
                                  </div>
                                  {weekDays.filter(d => !d.isWeekend || showWeekend).map((day) => {
                                    const dayKey = day.full
                                    const timeEntry = task.times[dayKey] || { hours: 0, minutes: 0, comment: "", lineID: undefined }
                                    const cellKey = `${task.id}-${dayKey}`
                                    const isDateDisabled = day.iso ? !isDateWithinEngagementRange(task.engagementID, day.iso) : false
                                    const isDisabled = timesheetStatus === 2 || timesheetStatus === 3 || isDateDisabled

                                    return (
                                      <div key={day.day} className="flex items-center justify-center gap-1">
                                        <div className={`flex items-center gap-1 border rounded px-2 py-1 bg-white min-w-[80px] justify-center ${isDisabled ? "opacity-50 cursor-not-allowed" : ""}`}>
                                          <input
                                            type="number"
                                            min="0"
                                            max="12"
                                            placeholder="0"
                                            value={timeEntry.hours || ""}
                                            onChange={(e) => {
                                              const hours = Number.parseInt(e.target.value) || 0
                                              const updatedEntry = { ...task, times: { ...task.times, [dayKey]: { ...timeEntry, hours } } }
                                              setWeeklyEntries(prev => prev.map(e => 
                                                e.id === task.id 
                                                  ? updatedEntry
                                                  : e
                                              ))
                                              triggerAutosave(updatedEntry, dayKey)
                                            }}
                                            disabled={isDisabled}
                                            className="w-8 text-center border-none outline-none text-sm disabled:cursor-not-allowed"
                                          />
                                          <span className="text-gray-400">:</span>
                                          <input
                                            type="number"
                                            min="0"
                                            max="59"
                                            step="5"
                                            placeholder="0"
                                            value={timeEntry.minutes || ""}
                                            onChange={(e) => {
                                              const minutes = Number.parseInt(e.target.value) || 0
                                              const updatedEntry = { ...task, times: { ...task.times, [dayKey]: { ...timeEntry, minutes } } }
                                              setWeeklyEntries(prev => prev.map(e => 
                                                e.id === task.id 
                                                  ? updatedEntry
                                                  : e
                                              ))
                                              triggerAutosave(updatedEntry, dayKey)
                                            }}
                                            disabled={isDisabled}
                                            className="w-8 text-center border-none outline-none text-sm disabled:cursor-not-allowed"
                                          />
                                        </div>
                                        <Popover open={commentPopovers[cellKey] || false} onOpenChange={(open) => {
                                          if (isDisabled) return
                                          setCommentPopovers(prev => ({ ...prev, [cellKey]: open }))
                                        }}>
                                          <PopoverTrigger asChild>
                                            <button 
                                              disabled={isDisabled}
                                              className={`p-1 hover:bg-gray-200 rounded ${isDisabled ? "opacity-50 cursor-not-allowed" : ""}`}
                                            >
                                              <MessageSquare className={`w-4 h-4 ${timeEntry.comment ? "text-blue-600" : "text-gray-400"}`} />
                                            </button>
                                          </PopoverTrigger>
                                          <PopoverContent className="w-80">
                                            <div className="space-y-2">
                                              <label className="text-sm font-medium">Comment (optional)</label>
                                              <Textarea
                                                placeholder="Add a comment..."
                                                value={commentTexts[cellKey] !== undefined ? commentTexts[cellKey] : (timeEntry.comment || "")}
                                                onChange={(e) => {
                                                  setCommentTexts(prev => ({ ...prev, [cellKey]: e.target.value }))
                                                }}
                                                disabled={timesheetStatus === 2 || timesheetStatus === 3}
                                                onBlur={() => {
                                                  // Only process if user actually interacted with the field
                                                  if (commentTexts[cellKey] !== undefined) {
                                                    const comment = commentTexts[cellKey] || ""
                                                    const originalComment = timeEntry.comment || ""
                                                    
                                                    // Only update and save if comment actually changed
                                                    if (comment !== originalComment) {
                                                      const updatedEntry = { ...task, times: { ...task.times, [dayKey]: { ...timeEntry, comment } } }
                                                      setWeeklyEntries(prev => prev.map(e => 
                                                        e.id === task.id 
                                                          ? updatedEntry
                                                          : e
                                                      ))
                                                      triggerAutosave(updatedEntry, dayKey)
                                                    }
                                                  }
                                                  
                                                  // Clear the temporary comment text from state
                                                  setCommentTexts(prev => {
                                                    const newTexts = { ...prev }
                                                    delete newTexts[cellKey]
                                                    return newTexts
                                                  })
                                                }}
                                                rows={3}
                                                className="resize-none"
                                              />
                                            </div>
                                          </PopoverContent>
                                        </Popover>
                                      </div>
                                    )
                                  })}
                                  <div className="text-center font-medium text-gray-800 flex items-center justify-center gap-2">
                                    <span>{taskHours > 0 || taskMins > 0 ? `${taskHours}h ${taskMins}m` : '-'}</span>
                                    <button
                                      onClick={() => {
                                        setItemToDelete({ type: 'task', id: task.id, name: task.taskName, engagementID: task.engagementID, taskID: task.taskID })
                                        setDeleteConfirmOpen(true)
                                      }}
                                      disabled={timesheetStatus === 2 || timesheetStatus === 3}
                                      className={`text-red-600 hover:text-red-700 ${(timesheetStatus === 2 || timesheetStatus === 3) ? "opacity-50 cursor-not-allowed" : ""}`}
                                      title="Remove task"
                                    >
                                      <Trash2 className="w-4 h-4" />
                                    </button>
                                  </div>
                                </div>
                              )
                            })}

                            {/* Add Task Dropdown Row */}
                            {isExpanded && addingEngagementId === engData.engagementID && (
                              <div className="grid gap-2 items-center py-2 px-4 bg-blue-50 border-t border-blue-200"
                                   style={{ gridTemplateColumns: `2fr repeat(${weekDays.filter(d => !d.isWeekend || showWeekend).length}, 1fr) 1.2fr` }}>
                                <div className="flex items-center gap-2 pl-10">
                                  <Select
                                    value={addingTaskId || ""}
                                    open={taskSelectOpen && addingEngagementId === engData.engagementID}
                                    onOpenChange={(open) => {
                                      setTaskSelectOpen(open)
                                      if (!open) {
                                        setAddingEngagementId(null)
                                        setAddingTaskId(null)
                                      }
                                    }}
                                    onValueChange={(value) => {
                                      const task = taskOptions.find(t => t.taskID.toString() === value)
                                      if (task) {
                                        // Check if task already exists for this engagement
                                        const taskExists = weeklyEntries.some(
                                          e => e.engagementID === engData.engagementID && e.taskID === task.taskID
                                        )
                                        if (taskExists) {
                                          setAddingTaskId(null)
                                          setAddingEngagementId(null)
                                          setTaskSelectOpen(false)
                                          return
                                        }
                                        
                                        const newTask: WeeklyTaskEntry = {
                                          id: `${engData.engagementID}-${task.taskID}-${Date.now()}`,
                                          engagementID: engData.engagementID,
                                          engagementName: engData.engagementName,
                                          taskID: task.taskID,
                                          taskName: task.taskName,
                                          times: {}
                                        }
                                        setWeeklyEntries(prev => [...prev, newTask])
                                        setAddingTaskId(null)
                                        setAddingEngagementId(null)
                                        setTaskSelectOpen(false)
                                      }
                                    }}
                                  >
                                    <SelectTrigger className="bg-white w-full">
                                      <SelectValue placeholder="Select Task" />
                                    </SelectTrigger>
                                    <SelectContent className="bg-white max-h-60 overflow-y-auto">
                                      {taskOptions
                                        .filter(t => !weeklyEntries.some(
                                          e => e.engagementID === engData.engagementID && e.taskID === t.taskID
                                        ))
                                        .map((t) => (
                                          <SelectItem key={t.taskID} value={t.taskID.toString()} className="hover:bg-gray-100">
                                            {t.taskName}
                                          </SelectItem>
                                        ))}
                                    </SelectContent>
                                  </Select>
                                  <button
                                    onClick={() => {
                                      setAddingEngagementId(null)
                                      setAddingTaskId(null)
                                      setTaskSelectOpen(false)
                                    }}
                                    className="text-gray-500 hover:text-gray-700"
                                  >
                                    <X className="w-4 h-4" />
                                  </button>
                                </div>
                                {weekDays.filter(d => !d.isWeekend || showWeekend).map(() => (
                                  <div key={Math.random()}></div>
                                ))}
                                <div></div>
                              </div>
                            )}
                          </div>
                        )
                      })}
                    </div>
                  )}

                  {/* Totals Row */}
                  {selectedEngagements.size > 0 && (
                    <div className="grid gap-2 items-center py-3 px-4 bg-gray-100 border-t-2 border-gray-300 font-semibold"
                         style={{ gridTemplateColumns: `2fr repeat(${weekDays.filter(d => !d.isWeekend || showWeekend).length}, 1fr) 1.2fr` }}>
                      <div className="text-gray-800">TOTAL</div>
                      {weekDays.filter(d => !d.isWeekend || showWeekend).map((day) => {
                        const dayTotal = weeklyEntries.reduce((sum, entry) => {
                          const time = entry.times[day.full] || { hours: 0, minutes: 0, comment: "" }
                          return sum + time.hours * 60 + time.minutes
                        }, 0)
                        const dayHours = Math.floor(dayTotal / 60)
                        const dayMins = dayTotal % 60
                        return (
                          <div key={day.day} className="text-center text-gray-800">
                            {dayHours > 0 || dayMins > 0 ? `${dayHours}h ${dayMins}m` : '-'}
                          </div>
                        )
                      })}
                      <div className="text-center text-gray-800">
                        {formatWeeklyHours(weekTotalHours)}
                      </div>
                    </div>
                  )}
                </div>
              </div>

              {/* Submit Section */}
              <div className="flex items-center justify-between pt-4 border-t">
                <div className="text-sm text-gray-600">
                  <span>TS Status: </span>
                  {timesheetStatus !== null && (
                    <Badge
                      variant="outline"
                      className={`text-xs ml-2 ${
                        timesheetStatus === 4 
                          ? "bg-red-100 text-red-700 border-red-300"
                          : timesheetStatus === 3
                          ? "bg-green-100 text-green-700 border-green-300"
                          : timesheetStatus === 2
                          ? "bg-yellow-100 text-yellow-700 border-yellow-300"
                          : "bg-gray-100 text-gray-700 border-gray-300"
                      }`}
                    >
                      {timesheetStatus === 4 ? "Rejected" : 
                       timesheetStatus === 3 ? "Approved" : 
                       timesheetStatus === 2 ? "Submitted" : "Pending"}
                    </Badge>
                  )}
                </div>
                <div className="flex gap-2">
                  <Button
                    onClick={async () => {
                      if (!timesheetId) return
                      try {
                        const res = await fetch(process.env.REACT_APP_API_URL + `/api/timesheet/getvptimesheetcomments?timesheetid=${timesheetId}`, { credentials: "include" })
                        if (res.ok) {
                          const data = await res.json()
                          setCommentsData(Array.isArray(data) ? data : [])
                          setIsCommentsOpen(true)
                        } else {
                          // If API fails or returns empty, still show modal with empty comments
                          setCommentsData([])
                          setIsCommentsOpen(true)
                        }
                      } catch (e) {
                        console.error("Failed to load comments", e)
                        // On error, still show modal with empty comments
                        setCommentsData([])
                        setIsCommentsOpen(true)
                      }
                    }}
                    disabled={!timesheetId || timesheetStatus === 1 || timesheetStatus === null}
                    variant="outline"
                    className="flex items-center gap-2"
                  >
                    <MessageSquare className="w-4 h-4" />
                    Comments for TS
                  </Button>
                  <Button
                    onClick={handleSubmitTimesheet}
                    disabled={!weekdaysFilled || weekTotalHoursExcludingWeekends < 40 || timesheetStatus === 2 || timesheetStatus === 3}
                    className={`${weekdaysFilled && weekTotalHoursExcludingWeekends >= 40
                      ? "bg-blue-600 hover:bg-blue-700"
                      : "bg-gray-400 cursor-not-allowed"
                      }`}
                  >
                    <Send className="w-4 h-4 mr-2" />
                    Submit for Approval
                  </Button>
                </div>
              </div>
            </div>
          </CardContent>
        </Card>

        {/* Modals */}
        <Dialog open={isSubmitOpen} onOpenChange={setIsSubmitOpen}>
          <DialogContent className={`max-w-sm bg-white`}>
            <DialogHeader>
              <DialogTitle className={'text-gray-900'}>Submit Confirmation</DialogTitle>
            </DialogHeader>
            <div className="space-y-3">
              <p className="text-sm text-gray-700">Are you sure you want to submit?</p>
              <div>
                <div className="flex items-center justify-between mb-1">
                <label className="block text-sm text-gray-600">Comments</label>
                  <span className="text-xs text-gray-500">
                  {submitComment.length}/1000
                </span>
              </div>
              <Textarea 
                value={submitComment} 
                onChange={(e) => setSubmitComment(e.target.value)} 
                placeholder="Optional comments"
                maxLength={1000}
              />
              </div>
              <div className="flex gap-2 pt-2">
                <Button variant="outline" onClick={() => setIsSubmitOpen(false)} className="flex-1">Cancel</Button>
                <Button onClick={doSubmitTimesheet} className="flex-1 bg-blue-600 hover:bg-blue-700">Submit</Button>
              </div>
            </div>
          </DialogContent>
        </Dialog>

        {(showSuccessToast || showWarnToast) && (
          <div
            style={{
              position: "fixed",
              top: "20px",
              right: "20px",
              backgroundColor: "white",
              color: showWarnToast ? "#92400e" : "black",
              padding: "12px 20px",
              borderRadius: "8px",
              boxShadow: "0px 4px 8px rgba(0,0,0,0.2)",
              zIndex: 1000,
              border: showWarnToast ? "2px solid #fbbf24" : "2px solid #10b981",
            }}
          >
            {showWarnToast ? warnMessage : successMessage}
          </div>
        )}

        <BulkEntryModal
          isOpen={isBulkModalOpen}
          onClose={() => setIsBulkModalOpen(false)}
          onSubmit={handleBulkSubmit}
        />

        {/* Delete Confirmation Modal */}
        <Dialog open={deleteConfirmOpen} onOpenChange={setDeleteConfirmOpen}>
          <DialogContent className={`max-w-sm bg-white`}>
            <DialogHeader>
              <DialogTitle className={'text-gray-900'}>Confirm Delete</DialogTitle>
            </DialogHeader>
            <div className="space-y-3">
              <p className="text-sm text-gray-700">
                Are you sure you want to delete <strong>{itemToDelete?.name}</strong>?
                {itemToDelete?.type === 'engagement' && ' This will also delete all associated tasks.'}
              </p>
              <div className="flex gap-2 pt-2">
                <Button variant="outline" onClick={() => {
                  setDeleteConfirmOpen(false)
                  setItemToDelete(null)
                }} className="flex-1">Cancel</Button>
                <Button onClick={async () => {
                  if (!itemToDelete || !timesheetId) {
                    setDeleteConfirmOpen(false)
                    setItemToDelete(null)
                    return
                  }

                  // Helper function to check if all time entries are 0:0
                  const hasAnyTimeEntries = (): boolean => {
                    const engagementID = itemToDelete.engagementID || itemToDelete.id as number
                    
                    if (itemToDelete.type === 'task') {
                      // Check if task has any non-zero time entries
                      const taskEntry = weeklyEntries.find(e => e.id === itemToDelete.id)
                      if (!taskEntry) return false
                      
                      // Check all days (MON-SUN)
                      return weekDays.some(day => {
                        const timeEntry = taskEntry.times[day.full] || { hours: 0, minutes: 0, comment: "", lineID: undefined }
                        return (timeEntry.hours || 0) > 0 || (timeEntry.minutes || 0) > 0
                      })
                    } else {
                      // Check if engagement has any non-zero time entries across all its tasks
                      const engagementTasks = weeklyEntries.filter(e => e.engagementID === engagementID)
                      if (engagementTasks.length === 0) return false
                      
                      // Check all tasks and all days
                      return engagementTasks.some(task => {
                        return weekDays.some(day => {
                          const timeEntry = task.times[day.full] || { hours: 0, minutes: 0, comment: "", lineID: undefined }
                          return (timeEntry.hours || 0) > 0 || (timeEntry.minutes || 0) > 0
                        })
                      })
                    }
                  }

                  const hasTimeEntries = hasAnyTimeEntries()

                  try {
                    // Only make API call if there are time entries
                    if (hasTimeEntries) {
                      const engagementID = itemToDelete.engagementID || itemToDelete.id as number
                      let url = `${process.env.REACT_APP_API_URL}/api/timesheet/${timesheetId}/${engagementID}`
                      
                      // Add taskId as query parameter if deleting a task
                      if (itemToDelete.type === 'task' && itemToDelete.taskID) {
                        url += `?taskId=${itemToDelete.taskID}`
                      }

                      const res = await fetch(url, {
                        method: "DELETE",
                        credentials: "include",
                      })

                      if (!res.ok) throw new Error(`${res.status}`)
                    }

                    // Update UI after deletion (whether API was called or not)
                    const engagementID = itemToDelete.engagementID || itemToDelete.id as number
                    if (itemToDelete.type === 'engagement') {
                      setSelectedEngagements(prev => {
                        const newSet = new Set(prev)
                        newSet.delete(engagementID)
                        return newSet
                      })
                      setWeeklyEntries(prev => prev.filter(e => e.engagementID !== engagementID))
                    } else {
                      setWeeklyEntries(prev => prev.filter(e => e.id !== itemToDelete.id))
                    }

                    // Reload data to ensure consistency (only if API was called)
                    if (hasTimeEntries) {
                      if (isViewingSpecificWeek) {
                        try {
                          const [range, yearStr] = currentWeek.split(", ")
                          const [startStr] = range.split(" - ")
                          const [monAbbr, dayStr] = startStr.split(" ")
                          const mm: { [k: string]: number } = { Jan: 0, Feb: 1, Mar: 2, Apr: 3, May: 4, Jun: 5, Jul: 6, Aug: 7, Sep: 8, Oct: 9, Nov: 10, Dec: 11 }
                          const monday = new Date(Number.parseInt(yearStr), mm[monAbbr], Number.parseInt(dayStr))
                          await loadWeekEntries(monday)
                        } catch (e) {
                          console.error("Failed to reload week entries", e)
                        }
                      } else {
                        await loadCurrentTimesheet()
                      }
                    }
                  } catch (e) {
                    console.error("Failed to delete", e)
                    setWarnMessage("Failed to delete. Please try again.")
                    setShowWarnToast(true)
                    setTimeout(() => setShowWarnToast(false), 3000)
                  }

                  setDeleteConfirmOpen(false)
                  setItemToDelete(null)
                }} className="flex-1 bg-red-600 hover:bg-red-700">Delete</Button>
              </div>
            </div>
          </DialogContent>
        </Dialog>

        <WeekSelector
          isOpen={isWeekSelectorOpen}
          onClose={() => setIsWeekSelectorOpen(false)}
          currentWeek={currentWeek}
          rejectedRanges={rejectedRanges}
          selectedDate={selectedDate}
          maxSelectableISO={v1CurrentEndISO ?? undefined}
          minSelectableISO={firstTimesheetStartISO ?? undefined}
          onWeekSelect={(week) => {
            setCurrentWeek(week)
            try {
              const [range, yearStr] = week.split(", ")
              const [startStr] = range.split(" - ")
              const [monAbbr, dayStr] = startStr.split(" ")
              const mm: { [k: string]: number } = { Jan: 0, Feb: 1, Mar: 2, Apr: 3, May: 4, Jun: 5, Jul: 6, Aug: 7, Sep: 8, Oct: 9, Nov: 10, Dec: 11 }
              const monday = new Date(Number.parseInt(yearStr), mm[monAbbr], Number.parseInt(dayStr))
              loadWeekEntries(monday)
              // Check if selected week matches current week
              const matchesCurrentWeek = checkIfWeekMatchesCurrentWeek(monday)
              setIsGoToCurrentTSDisabled(matchesCurrentWeek)
            } catch (e) {
              console.error("Failed to parse week label", e)
            }
            setIsWeekSelectorOpen(false)
          }}
        />

        <CommentsModalEmp
          isOpen={isCommentsOpen}
          onClose={() => setIsCommentsOpen(false)}
          title={`Timesheet #${timesheetId ?? ''}`}
          comments={
            commentsData.map((c: any, idx: number) => ({
              id: idx + 1,
              user: {
                name: c.commentByUser ?? "",
                initials: (c.commentByUser?.split(' ').map((p: string) => p[0]).join('') ?? 'U').slice(0,2).toUpperCase(),
              },
              action: c.commentTypeText ?? "",
              timestamp: new Date(c.commentDate).toLocaleString(),
              commentText: c.commentText && c.commentText.trim().length > 0 ? c.commentText : undefined,
            }))
          }
        />
      </div>
    </TooltipProvider>
  )
}