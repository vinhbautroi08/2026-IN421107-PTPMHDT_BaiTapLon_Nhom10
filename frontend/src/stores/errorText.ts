import axios from 'axios';

export const errorText = (e: unknown): string =>
  axios.isAxiosError(e) ? (e.response?.data?.detail ?? 'Không thực hiện được yêu cầu.') : 'Đã xảy ra lỗi.';
