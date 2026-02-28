import { apiClient } from './api/apiClient';
import { Notification, PagedResponse, ApiResponse, NotificationType } from '../types';

interface NotificationFilter {
  isRead?: boolean;
  type?: NotificationType;
  page?: number;
  pageSize?: number;
}

class NotificationService {
  /**
   * Ottieni lista notifiche
   */
  async getNotifications(filter?: NotificationFilter): Promise<PagedResponse<Notification>> {
    const params = new URLSearchParams();

    if (filter) {
      if (filter.isRead !== undefined) params.append('isRead', filter.isRead.toString());
      if (filter.type !== undefined) params.append('type', filter.type.toString());
      if (filter.page) params.append('page', filter.page.toString());
      if (filter.pageSize) params.append('pageSize', filter.pageSize.toString());
    }

    return await apiClient.get<PagedResponse<Notification>>(
      `/notifications?${params.toString()}`
    );
  }

  /**
   * Ottieni dettagli notifica per ID
   */
  async getNotificationById(id: number): Promise<Notification> {
    const response = await apiClient.get<ApiResponse<Notification>>(
      `/notifications/${id}`
    );

    if (response.success && response.data) {
      return response.data;
    }

    throw new Error(response.message || 'Notifica non trovata');
  }

  /**
   * Ottieni conteggio notifiche non lette
   */
  async getUnreadCount(): Promise<number> {
    const response = await apiClient.get<ApiResponse<number>>(
      '/notifications/unread/count'
    );

    if (response.success && response.data !== undefined) {
      return response.data;
    }

    return 0;
  }

  /**
   * Segna notifica come letta
   */
  async markAsRead(id: number): Promise<Notification> {
    const response = await apiClient.put<ApiResponse<Notification>>(
      `/notifications/${id}/mark-read`
    );

    if (response.success && response.data) {
      return response.data;
    }

    throw new Error(response.message || 'Errore nell\'aggiornamento notifica');
  }

  /**
   * Segna tutte le notifiche come lette
   */
  async markAllAsRead(): Promise<void> {
    await apiClient.put('/notifications/mark-all-read');
  }

  /**
   * Elimina notifica
   */
  async deleteNotification(id: number): Promise<void> {
    await apiClient.delete(`/notifications/${id}`);
  }
}

// Export singleton instance
export const notificationService = new NotificationService();
