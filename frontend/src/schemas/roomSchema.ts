import { z } from 'zod';

export const roomSchema = z.object({
  buildingId: z.string().uuid('Chọn tòa nhà'),
  roomNumber: z.string().trim().min(1, 'Nhập số phòng').max(20, 'Tối đa 20 ký tự'),
  maxCapacity: z.coerce.number().int('Phải là số nguyên').min(1, 'Ít nhất 1').max(20, 'Tối đa 20'),
  monthlyRentFee: z.coerce.number().min(0, 'Không được âm'),
});

export type RoomFormValues = z.infer<typeof roomSchema>;
