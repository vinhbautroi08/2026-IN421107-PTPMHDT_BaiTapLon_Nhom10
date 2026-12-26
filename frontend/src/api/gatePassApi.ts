import { axiosClient } from './axiosClient';

export type Direction = 'In' | 'Out';

export interface MyGatePass {
  token: string; qrImageBase64: string; studentCode: string; fullName: string;
  buildingName: string; roomNumber: string; contractEndDate: string; expiresAt: string; daysLeft: number;
}
export interface ScanResult {
  studentCode: string; fullName: string; buildingName: string; roomNumber: string;
  direction: Direction; scannedAt: string; isLateCurfew: boolean; expiresAt: string;
}
export interface GateLog {
  id: string; studentCode: string; fullName: string; roomNumber: string;
  direction: Direction; scannedAt: string; isLateCurfew: boolean;
}
export interface DashboardSummary {
  totalCapacity: number; totalOccupied: number; occupancyRate: number;
  totalCollected: number; totalOutstanding: number; lateEntries30Days: number;
  buildings: { buildingName: string; capacity: number; occupied: number; rate: number }[];
  months: { month: string; collected: number; outstanding: number }[];
  topViolators: { studentCode: string; fullName: string; count: number; lastAt: string }[];
}

export const gatePassApi = {
  getMyQr: () => axiosClient.get<MyGatePass>('/gate-passes/my-qr').then((r) => r.data),
  scan: (body: { token: string; direction: Direction }) =>
    axiosClient.post<ScanResult>('/gate-passes/scan', body).then((r) => r.data),
  getLogs: (params: { page: number; pageSize: number; lateOnly: boolean }) =>
    axiosClient.get<{ items: GateLog[]; total: number }>('/gate-passes/logs', { params }).then((r) => r.data),
  getDashboard: () => axiosClient.get<DashboardSummary>('/dashboard/summary').then((r) => r.data),
};
