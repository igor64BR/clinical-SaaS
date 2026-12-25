import { Injectable } from '@angular/core';
import {
  getApiPaymentsAppointmentsByAppointmentId,
  getApiPaymentsLedger,
  getApiPaymentsRefundsPending,
  getApiPaymentsRefundsPendingCount,
  postApiPaymentsAppointmentsByAppointmentIdPayments,
  postApiPaymentsPaymentsByPaymentIdRefunds,
} from '../../api/generated/sdk.gen';
import type {
  ChargeResponse,
  LedgerResponse,
  PendingRefundCountResponse,
  PendingRefundsResponse,
  RefundRequest,
  RegisterPaymentRequest,
} from '../../api/generated/types.gen';
import { Outcome, guarded } from '../patients/patients.service';

export const LEDGER_PAGE_SIZE = 20;

/** Wraps the generated payments client; screens never call it directly. */
@Injectable({ providedIn: 'root' })
export class PaymentsService {
  charge(appointmentId: string): Promise<Outcome<ChargeResponse>> {
    return guarded(() => getApiPaymentsAppointmentsByAppointmentId({ path: { appointmentId } }));
  }

  register(appointmentId: string, body: RegisterPaymentRequest): Promise<Outcome<ChargeResponse>> {
    return guarded(() =>
      postApiPaymentsAppointmentsByAppointmentIdPayments({ path: { appointmentId }, body }),
    );
  }

  refund(paymentId: string, body: RefundRequest): Promise<Outcome<ChargeResponse>> {
    return guarded(() => postApiPaymentsPaymentsByPaymentIdRefunds({ path: { paymentId }, body }));
  }

  pendingRefundCount(unitId: string): Promise<Outcome<PendingRefundCountResponse>> {
    return guarded(() => getApiPaymentsRefundsPendingCount({ query: { unitId } }));
  }

  pendingRefunds(unitId: string): Promise<Outcome<PendingRefundsResponse>> {
    return guarded(() => getApiPaymentsRefundsPending({ query: { unitId } }));
  }

  ledger(
    unitId: string,
    from: string,
    to: string,
    page = 1,
    pageSize = LEDGER_PAGE_SIZE,
  ): Promise<Outcome<LedgerResponse>> {
    return guarded(() => getApiPaymentsLedger({ query: { unitId, from, to, page, pageSize } }));
  }
}
