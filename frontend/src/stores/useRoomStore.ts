import { create } from 'zustand';
import { roomApi, type Building, type CreateRoomBody, type Room, type RoomFilter } from '../api/roomApi';
import { errorText } from './errorText';

interface RoomState {
  buildings: Building[];
  rooms: Room[];
  total: number;
  filter: RoomFilter;
  loading: boolean;
  error: string | null;
  loadBuildings: () => Promise<void>;
  loadRooms: (filter?: RoomFilter) => Promise<void>;
  createRoom: (body: CreateRoomBody) => Promise<boolean>;
}

export const useRoomStore = create<RoomState>((set, get) => ({
  buildings: [],
  rooms: [],
  total: 0,
  filter: { page: 1, pageSize: 10 },
  loading: false,
  error: null,

  loadBuildings: async () => {
    try {
      set({ buildings: await roomApi.getBuildings() });
    } catch (e) {
      set({ error: errorText(e) });
    }
  },

  loadRooms: async (changes) => {
    const filter = { ...get().filter, ...changes };
    set({ filter, loading: true, error: null });
    try {
      const result = await roomApi.getAvailableRooms(filter);
      set({ rooms: result.items, total: result.total, loading: false });
    } catch (e) {
      set({ loading: false, error: errorText(e) });
    }
  },

  createRoom: async (body) => {
    set({ error: null });
    try {
      await roomApi.createRoom(body);
      await get().loadRooms();
      return true;
    } catch (e) {
      set({ error: errorText(e) });
      return false;
    }
  },
}));
