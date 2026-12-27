import { axiosClient } from './axiosClient';
import type { PagedResult } from './roomApi';

export type ContractStatus = 'Active' | 'Expired' | 'Terminated';

export interface Contract {
  id: string; contractCode: string; studentId: string; studentCode: string; studentName: string;
  roomId: string; roomNumber: string; startDate: string; endDate: string;
  depositAmount: number; status: ContractStatus;
}
export interface ContractFilter {
  status?: ContractStatus; roomId?: string; page?: number; pageSize?: number;
}
export interface CreateContractBody {
  studentId: string; roomId: string; startDate: string; endDate: string; depositAmount: number;
}
export interface TerminateBody {
  force: boolean; reason?: string;
}

export const contractApi = {
  getContracts: (params: ContractFilter) =>
    axiosClient.get<PagedResult<Contract>>('/contracts', { params }).then((r) => r.data),
  getMine: () => axiosClient.get<Contract>('/contracts/me').then((r) => r.data),
  create: (body: CreateContractBody) => axiosClient.post<string>('/contracts', body).then((r) => r.data),
  transfer: (id: string, targetRoomId: string) => axiosClient.post(`/contracts/${id}/transfer`, { targetRoomId }),
  renew: (id: string, newEndDate: string) => axiosClient.patch(`/contracts/${id}/renew`, { newEndDate }),
  terminate: (id: string, body: TerminateBody) => axiosClient.patch(`/contracts/${id}/terminate`, body),
};
