import axios from 'axios';

export const axiosClient = axios.create({ baseURL: '/api/v1' });

// TẠM: tự lấy token Admin của môi trường dev. Thay bằng đăng nhập thật của TV1.
let token: Promise<string> | undefined;

axiosClient.interceptors.request.use(async (config) => {
  if (import.meta.env.DEV) {
    token ??= axios.post<{ accessToken: string }>('/dev/token/Admin').then((r) => r.data.accessToken);
    config.headers.Authorization = `Bearer ${await token.catch((e) => { token = undefined; throw e; })}`;
  }
  return config;
});
