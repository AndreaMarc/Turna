// Types per autenticazione

export enum UserRole {
  SuperAdmin = 0,
  Owner = 1,
  Manager = 2,
  Employee = 3,
}

export interface User {
  id: number;
  email: string;
  firstName: string;
  lastName: string;
  fullName: string;
  phoneNumber?: string;
  role: UserRole;
  companyId?: number;
  companyName?: string;
  siteId?: number;
  siteName?: string;
  isActive: boolean;
  createdAt: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  email: string;
  password: string;
  firstName: string;
  lastName: string;
  phoneNumber?: string;
  role: UserRole;
  companyId?: number;
  siteId?: number;
}

export interface AuthResponse {
  token: string;
  expiresAt: string;
  user: User;
}

export interface ApiResponse<T> {
  success: boolean;
  data?: T;
  message?: string;
  errors?: string[];
  timestamp?: string;
}
