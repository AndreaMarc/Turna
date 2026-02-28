export interface SiteStatus {
  siteId: number;
  siteName: string;
  isOpen: boolean;
  lastStatusChange: string;
  changedByUserName: string;
  notes?: string;
}

export interface ChangeSiteStatusRequest {
  isOpen: boolean;
  notes?: string;
}

export interface SiteOverview {
  siteId: number;
  siteName: string;
  address: string;
  city: string;
  isOpen: boolean;
  lastStatusChange?: string;
  changedByUserName?: string;
  activeEmployeesCount: number;
  totalEmployeesCount: number;
  presentEmployeesCount: number;
  scheduledEmployeesToday: number;
  managerName?: string;
}

export interface SiteStatusHistory {
  id: number;
  siteId: number;
  siteName: string;
  wasOpened: boolean;
  timestamp: string;
  changedByUserName: string;
  notes?: string;
}
