import axios from 'axios';
import { create } from 'zustand';
import { gatePassApi, type DashboardSummary, type GateLog, type MyGatePass, type ScanResult } from '../api/gatePassApi';
import type { GateScanInput } from '../schemas/gateScanSchema';

export const errorMessage = (e: unknown) =>
  axios.isAxiosError(e) ? (e.response?.data?.detail ?? 'Không kết nối được máy chủ.') : 'Đã xảy ra lỗi.';

export type ScanOutcome =
  | { kind: 'ok'; result: ScanResult }
  | { kind: 'rejected'; message: string };

interface GateState {
  myPass: MyGatePass | null;
  outcome: ScanOutcome | null;
  logs: GateLog[];
  logTotal: number;
  dashboard: DashboardSummary | null;
  loading: boolean;
  error: string | null;
  loadMyPass: () => Promise<void>;
  scan: (input: GateScanInput) => Promise<ScanOutcome>;
  loadLogs: (page: number, lateOnly: boolean) => Promise<void>;
  loadDashboard: () => Promise<void>;
  reset: () => void;
}

const initial = { myPass: null, outcome: null, logs: [], logTotal: 0, dashboard: null, loading: false, error: null };

export const useGateStore = create<GateState>((set) => {
  const run = async (work: () => Promise<Partial<GateState>>) => {
    set({ loading: true, error: null });
    try {
      set({ ...(await work()), loading: false });
    } catch (e) {
      set({ loading: false, error: errorMessage(e) });
    }
  };

  return {
    ...initial,
    loadMyPass: () => {
      set({ myPass: null });
      return run(async () => ({ myPass: await gatePassApi.getMyQr() }));
    },
    scan: async (input) => {
      set({ loading: true, outcome: null });
      let outcome: ScanOutcome;
      try {
        outcome = { kind: 'ok', result: await gatePassApi.scan(input) };
      } catch (e) {
        outcome = { kind: 'rejected', message: errorMessage(e) };
      }
      set({ outcome, loading: false });
      return outcome;
    },
    loadLogs: (page, lateOnly) =>
      run(async () => {
        const data = await gatePassApi.getLogs({ page, pageSize: 10, lateOnly });
        return { logs: data.items, logTotal: data.total };
      }),
    loadDashboard: () => run(async () => ({ dashboard: await gatePassApi.getDashboard() })),
    reset: () => set(initial),
  };
});
