import { axiosClient } from './axiosClient';

export interface MeterReading {
  id: string; roomId: string; billingMonth: string;
  electricOldIndex: number; electricNewIndex: number; electricUsage: number;
  waterOldIndex: number; waterNewIndex: number; waterUsage: number;
}
export interface BillShare {
  studentId: string; daysStayed: number; shareAmount: number; penaltyAmount: number; paidAmount: number; balance: number;
}
export interface UtilityBill {
  id: string; roomId: string; billingMonth: string; electricAmount: number; waterAmount: number;
  penaltyAmount: number; totalAmount: number; paidAmount: number; dueDate: string; status: string; shares: BillShare[];
}
export interface ReadingBody {
  roomId: string; billingMonth: string; electricNewIndex: number; waterNewIndex: number;
  electricOldIndex?: number; waterOldIndex?: number;
}
export interface PaymentBody {
  studentId: string; amount: number; method: 'Cash' | 'BankTransfer'; transactionCode?: string;
}

export const utilityApi = {
  getReadings: (params: { roomId?: string; billingMonth?: string }) =>
    axiosClient.get<MeterReading[]>('/utility-readings', { params }).then((r) => r.data),
  recordReading: (body: ReadingBody) => axiosClient.post<MeterReading>('/utility-readings', body).then((r) => r.data),
  getBills: (params: { roomId?: string; billingMonth?: string }) =>
    axiosClient.get<UtilityBill[]>('/utility-bills', { params }).then((r) => r.data),
  generateBill: (body: { roomId: string; billingMonth: string }) =>
    axiosClient.post<UtilityBill>('/utility-bills/generate', body).then((r) => r.data),
  pay: (billId: string, body: PaymentBody) => axiosClient.post(`/utility-bills/${billId}/payments`, body),
  getReceipt: (billId: string) =>
    axiosClient.get<Blob>(`/utility-bills/${billId}/receipt-pdf`, { responseType: 'blob' }).then((r) => r.data),
};
