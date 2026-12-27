import axios from 'axios';
import { create } from 'zustand';
import { utilityApi, type MeterReading, type PaymentBody, type ReadingBody, type UtilityBill } from '../api/utilityApi';

const errorText = (e: unknown) =>
  axios.isAxiosError(e) ? (e.response?.data?.detail ?? 'Không thực hiện được yêu cầu.') : 'Đã xảy ra lỗi.';

interface UtilityState {
  readings: MeterReading[];
  bills: UtilityBill[];
  loading: boolean;
  error: string | null;
  loadReadings: () => Promise<boolean>;
  loadBills: () => Promise<boolean>;
  recordReading: (body: ReadingBody) => Promise<boolean>;
  generateBill: (roomId: string, billingMonth: string) => Promise<boolean>;
  pay: (billId: string, body: PaymentBody) => Promise<boolean>;
}

export const useUtilityStore = create<UtilityState>((set) => {
  const run = async (work: () => Promise<Partial<UtilityState>>) => {
    set({ loading: true, error: null });
    try {
      set({ ...(await work()), loading: false });
      return true;
    } catch (e) {
      set({ loading: false, error: errorText(e) });
      return false;
    }
  };

  return {
    readings: [],
    bills: [],
    loading: false,
    error: null,
    loadReadings: () => run(async () => ({ readings: await utilityApi.getReadings({}) })),
    loadBills: () => run(async () => ({ bills: await utilityApi.getBills({}) })),
    recordReading: (body) =>
      run(async () => {
        await utilityApi.recordReading(body);
        return { readings: await utilityApi.getReadings({}) };
      }),
    generateBill: (roomId, billingMonth) =>
      run(async () => {
        await utilityApi.generateBill({ roomId, billingMonth });
        return { bills: await utilityApi.getBills({}) };
      }),
    pay: (billId, body) =>
      run(async () => {
        await utilityApi.pay(billId, body);
        return { bills: await utilityApi.getBills({}) };
      }),
  };
});
