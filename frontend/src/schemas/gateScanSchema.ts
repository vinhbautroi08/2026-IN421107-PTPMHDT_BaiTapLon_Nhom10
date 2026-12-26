import { z } from 'zod';

export const gateScanSchema = z.object({
  token: z
    .string()
    .trim()
    .min(1, 'Hãy quét hoặc dán mã QR.')
    .max(300, 'Mã quá dài.')
    .regex(/^[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+$/, 'Đây không phải mã QR của DormHub.'),
  direction: z.enum(['In', 'Out']),
});

export type GateScanInput = z.infer<typeof gateScanSchema>;
