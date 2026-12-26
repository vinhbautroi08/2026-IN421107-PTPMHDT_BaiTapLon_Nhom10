const zone = { timeZone: 'Asia/Ho_Chi_Minh' } as const;
export const formatDateTime = (iso: string) => new Date(iso).toLocaleString('vi-VN', zone);
export const formatDate = (isoDate: string) => isoDate.split('-').reverse().join('/');
export const formatMoney = (value: number) => `${value.toLocaleString('vi-VN')} đ`;
