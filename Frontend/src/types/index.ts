// Export centralizzato di tutti i types

export * from './auth.types';
export * from './shift.types';
export * from './site.types';
export * from './emergencyReport.types';

// Types comuni
export interface ApiResponse<T> {
  success: boolean;
  data?: T;
  message?: string;
  errors?: string[];
  timestamp?: string;
}

export interface PagedResponse<T> {
  success: boolean;
  data: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  message?: string;
}

// Request/Notification types
export enum RequestType {
  Leave = 0,
  SwapShift = 1,
  ExtraShift = 2,
  Absence = 3,
}

export enum RequestStatus {
  Pending = 0,
  Approved = 1,
  Rejected = 2,
  Cancelled = 3,
}

export interface ShiftRequest {
  id: number;
  employeeId: number;
  employeeName: string;
  shiftId?: number;
  shiftDetails?: string;
  type: string;
  status: string;
  requestedDateStart: string;
  requestedDateEnd?: string;
  reason?: string;
  swapWithEmployeeId?: number;
  swapWithEmployeeName?: string;
  approvedBy?: number;
  approvedByName?: string;
  approvedAt?: string;
  rejectionReason?: string;
  createdAt: string;
}

export enum NotificationType {
  ShiftAssigned = 0,
  ShiftChanged = 1,
  ShiftCancelled = 2,
  RequestApproved = 3,
  RequestRejected = 4,
  SwapRequest = 5,
  Reminder = 6,
  Announcement = 7,
}

export interface Notification {
  id: number;
  userId: number;
  type: string;
  title: string;
  message: string;
  relatedEntityType?: string;
  relatedEntityId?: number;
  isRead: boolean;
  readAt?: string;
  sentAt: string;
}
