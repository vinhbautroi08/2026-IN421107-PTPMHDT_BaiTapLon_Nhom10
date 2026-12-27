import { axiosClient } from './axiosClient';
import type { Gender, PagedResult } from './roomApi';

export interface Student {
  id: string; studentCode: string; fullName: string; gender: Gender; faculty: string; phone: string;
}

export const studentApi = {
  search: (search: string) =>
    axiosClient.get<PagedResult<Student>>('/students', { params: { search, pageSize: 100 } }).then((r) => r.data.items),
};
