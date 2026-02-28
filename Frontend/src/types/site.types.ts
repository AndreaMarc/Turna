export interface Site {
  id: number;
  companyId: number;
  companyName: string;
  name: string;
  address: string;
  city: string;
  postalCode?: string;
  phoneNumber?: string;
  managerId?: number;
  managerName?: string;
  openingHours?: string;
  isActive: boolean;
  employeeCount: number;
  createdAt: string;
}

export interface CreateSiteRequest {
  companyId: number;
  name: string;
  address: string;
  city: string;
  postalCode?: string;
  phoneNumber?: string;
  managerId?: number;
  openingHours?: string;
}

export interface UpdateSiteRequest {
  name?: string;
  address?: string;
  city?: string;
  postalCode?: string;
  phoneNumber?: string;
  managerId?: number;
  openingHours?: string;
  isActive?: boolean;
}

export interface SiteFilter {
  companyId?: number;
  isActive?: boolean;
  search?: string;
  page?: number;
  pageSize?: number;
}
