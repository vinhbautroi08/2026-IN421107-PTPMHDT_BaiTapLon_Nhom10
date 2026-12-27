import { create } from 'zustand';
import {
  contractApi, type Contract, type ContractFilter, type CreateContractBody, type TerminateBody,
} from '../api/contractApi';
import { errorText } from './errorText';

interface ContractState {
  contracts: Contract[];
  total: number;
  filter: ContractFilter;
  loading: boolean;
  error: string | null;
  loadContracts: (filter?: ContractFilter) => Promise<void>;
  createContract: (body: CreateContractBody) => Promise<boolean>;
  transfer: (id: string, targetRoomId: string) => Promise<boolean>;
  renew: (id: string, newEndDate: string) => Promise<boolean>;
  terminate: (id: string, body: TerminateBody) => Promise<boolean>;
}

export const useContractStore = create<ContractState>((set, get) => {
  // Gọi API ghi, thành công thì tải lại danh sách
  const run = async (action: () => Promise<unknown>) => {
    set({ error: null });
    try {
      await action();
      await get().loadContracts();
      return true;
    } catch (e) {
      set({ error: errorText(e) });
      return false;
    }
  };

  return {
    contracts: [],
    total: 0,
    filter: { page: 1, pageSize: 10 },
    loading: false,
    error: null,

    loadContracts: async (changes) => {
      const filter = { ...get().filter, ...changes };
      set({ filter, loading: true, error: null });
      try {
        const result = await contractApi.getContracts(filter);
        set({ contracts: result.items, total: result.total, loading: false });
      } catch (e) {
        set({ loading: false, error: errorText(e) });
      }
    },

    createContract: (body) => run(() => contractApi.create(body)),
    transfer: (id, targetRoomId) => run(() => contractApi.transfer(id, targetRoomId)),
    renew: (id, newEndDate) => run(() => contractApi.renew(id, newEndDate)),
    terminate: (id, body) => run(() => contractApi.terminate(id, body)),
  };
});
