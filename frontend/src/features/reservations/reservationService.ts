import { apiClient } from '../../api/client';
import type {
  Reservation,
  ReservationCollection,
  ReservationPage,
  ReservationQuery,
} from './reservationTypes';

export const reservationService = {
  async list(query: ReservationQuery): Promise<ReservationPage> {
    const { data } = await apiClient.get<ReservationPage>('/reservations', { params: query });
    return data;
  },
  async get(id: number): Promise<Reservation> {
    const { data } = await apiClient.get<Reservation>(`/reservations/${id}`);
    return data;
  },
  async create(memberId: number, resourceId: number): Promise<Reservation> {
    const { data } = await apiClient.post<Reservation>('/reservations', { memberId, resourceId });
    return data;
  },
  async cancel(id: number, reason: string): Promise<Reservation> {
    const { data } = await apiClient.put<Reservation>(`/reservations/${id}/cancel`, { reason });
    return data;
  },
  async collect(id: number): Promise<ReservationCollection> {
    const { data } = await apiClient.post<ReservationCollection>(`/reservations/${id}/collect`);
    return data;
  },
};
