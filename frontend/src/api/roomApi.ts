import { axiosClient } from './axiosClient';

export type Gender = 'Male' | 'Female';
export type RoomStatus = 'Available' | 'Full' | 'Maintenance';

export interface PagedResult<T> {
  items: T[]; total: number; page: number; pageSize: number;
}
export interface Building {
  id: string; code: string; name: string; genderPolicy: Gender; curfewTime: string;
}
export interface Room {
  id: string; buildingId: string; buildingName: string; roomNumber: string;
  maxCapacity: number; currentOccupancy: number; genderType: Gender;
  monthlyRentFee: number; status: RoomStatus;
}
export interface RoomFilter {
  buildingId?: string; gender?: Gender; minCapacity?: number;
  minRent?: number; maxRent?: number; page?: number; pageSize?: number;
}
export interface CreateRoomBody {
  buildingId: string; roomNumber: string; maxCapacity: number; monthlyRentFee: number;
}

export const roomApi = {
  getBuildings: () => axiosClient.get<Building[]>('/buildings').then((r) => r.data),
  getAvailableRooms: (params: RoomFilter) =>
    axiosClient.get<PagedResult<Room>>('/rooms/available', { params }).then((r) => r.data),
  createRoom: (body: CreateRoomBody) => axiosClient.post<string>('/rooms', body).then((r) => r.data),
  updateStatus: (roomId: string, status: RoomStatus) => axiosClient.patch(`/rooms/${roomId}/status`, { status }),
};
