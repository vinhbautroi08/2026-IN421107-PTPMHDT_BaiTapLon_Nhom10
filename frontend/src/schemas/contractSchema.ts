import { z } from 'zod';

const date = z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Chọn ngày');

export const contractSchema = z
  .object({
    studentId: z.string().uuid('Chọn sinh viên'),
    roomId: z.string().uuid('Chọn phòng'),
    startDate: date,
    endDate: date,
    depositAmount: z.coerce.number().min(0, 'Không được âm'),
  })
  .refine((v) => v.endDate > v.startDate, { path: ['endDate'], message: 'Ngày kết thúc phải sau ngày bắt đầu' });

export const transferSchema = z.object({ targetRoomId: z.string().uuid('Chọn phòng mới') });

export const renewSchema = z.object({ newEndDate: date });

export const terminateSchema = z
  .object({ force: z.boolean(), reason: z.string().max(500, 'Tối đa 500 ký tự').optional() })
  .refine((v) => !v.force || !!v.reason?.trim(), { path: ['reason'], message: 'Cưỡng chế phải có lý do' });

export type ContractFormValues = z.infer<typeof contractSchema>;
