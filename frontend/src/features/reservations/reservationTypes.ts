import type { PagedResult } from '../catalog/catalogTypes';
import type { LoanReceipt } from '../circulation/circulationTypes';

export type ReservationStatus = 'Waiting' | 'Allocated' | 'Collected' | 'Expired' | 'Cancelled';

export interface Reservation {
  reservationId: number;
  resourceId: number;
  resourceTitle: string;
  memberId: number;
  memberName: string;
  memberIdType: string;
  memberIdNumber: string;
  createdAt: string;
  status: ReservationStatus;
  allocatedCopyId: number | null;
  allocatedAt: string | null;
  collectionDeadline: string | null;
  loanItemId: number | null;
  loanId: number | null;
  cancelReason: string | null;
  closedAt: string | null;
  queuePosition: number | null;
}

export interface ReservationQuery {
  memberId?: number;
  resourceId?: number;
  status?: ReservationStatus;
  page: number;
  pageSize: number;
}

export interface ReservationPage extends PagedResult<Reservation> {}

export interface ReservationCollection {
  reservation: Reservation;
  receipt: LoanReceipt;
}
