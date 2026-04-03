export interface ApiResponse<T> {
  success: boolean;
  data?: T;
  message?: string;
  errors?: string[];
}

export interface PagedResponse<T> {
  success: boolean;
  data: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface Customer {
  id: number;
  email: string;
  firstName: string;
  lastName: string;
  fullName: string;
  loyaltyCards: LoyaltyCard[];
}

export interface LoyaltyCard {
  id: number;
  companyId: number;
  companyName: string;
  loyaltyCode: string;
  pointsBalance: number;
  isActive: boolean;
  createdAt: string;
}

export interface PointsTransaction {
  id: number;
  points: number;
  type: string;
  description?: string;
  processedByName?: string;
  siteName?: string;
  createdAt: string;
}

export interface Prize {
  id: number;
  companyId: number;
  name: string;
  description?: string;
  pointsCost: number;
  imageUrl?: string;
  sortOrder: number;
  isActive: boolean;
}

export interface PrizeRedemption {
  id: number;
  prizeName: string;
  pointsSpent: number;
  status: string;
  siteName?: string;
  processedByName?: string;
  createdAt: string;
  completedAt?: string;
}

export interface LoginResponse {
  token: string;
  expiresAt: string;
  customer: Customer;
}
