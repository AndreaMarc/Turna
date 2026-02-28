export enum TimeEntryType {
  CheckIn = 0,
  CheckOut = 1
}

export interface TimeEntry {
  id: number;
  employeeId: number;
  siteId: number;
  shiftId?: number;
  type: TimeEntryType;
  timestamp: string;
  gpsCoordinates?: string;
  notes?: string;
  isManualEntry: boolean;
  manualEntryByUserId?: number;
  createdAt: string;
}

export interface CheckInRequest {
  gpsCoordinates?: string;
  notes?: string;
}

export interface CheckOutRequest {
  gpsCoordinates?: string;
  notes?: string;
}

export interface TimeEntryStatusResponse {
  isCheckedIn: boolean;
  lastEntry?: TimeEntry;
}

export interface EmployeeAttendance {
  employeeId: number;
  employeeName: string;
  lastEntryType: TimeEntryType;
  lastEntryTime: string;
}

export interface SiteAttendanceResponse {
  siteId: number;
  date: string;
  totalEmployees: number;
  scheduledEmployees: number;
  currentlyPresent: number;
  checkedInEmployees: EmployeeAttendance[];
  checkedOutEmployees: EmployeeAttendance[];
}
