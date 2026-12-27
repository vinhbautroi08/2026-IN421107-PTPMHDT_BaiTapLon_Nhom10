import { z } from 'zod';

const month = z.string().regex(/^\d{4}-(0[1-9]|1[0-2])$/, 'Kỳ phải có dạng yyyy-MM');
const index = z.coerce.number().int('Phải là số nguyên').min(0, 'Không được âm');
const optionalIndex = z.preprocess((v) => (v === '' || v === undefined ? undefined : v), index.optional());

export const meterReadingSchema = z
  .object({
    roomId: z.string().uuid('Mã phòng không hợp lệ'),
    billingMonth: month,
    electricNewIndex: index,
    waterNewIndex: index,
    electricOldIndex: optionalIndex,
    waterOldIndex: optionalIndex,
  })
  .refine((v) => v.electricOldIndex === undefined || v.electricNewIndex >= v.electricOldIndex, {
    path: ['electricNewIndex'], message: 'Chỉ số điện mới phải lớn hơn hoặc bằng chỉ số cũ',
  })
  .refine((v) => v.waterOldIndex === undefined || v.waterNewIndex >= v.waterOldIndex, {
    path: ['waterNewIndex'], message: 'Chỉ số nước mới phải lớn hơn hoặc bằng chỉ số cũ',
  });

export const paymentSchema = z
  .object({
    studentId: z.string().min(1, 'Chọn sinh viên'),
    amount: z.coerce.number().int('Phải là số nguyên').positive('Số tiền phải lớn hơn 0'),
    method: z.enum(['Cash', 'BankTransfer']),
    transactionCode: z.string().max(100).optional(),
  })
  .refine((v) => v.method === 'Cash' || !!v.transactionCode?.trim(), {
    path: ['transactionCode'], message: 'Chuyển khoản cần mã giao dịch',
  });
