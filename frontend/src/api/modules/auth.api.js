import { apiRequest, setAuthToken } from "../apiClient";
import { API_ENDPOINTS } from "../endpoints";

export const authApi = {
  register: (payload) =>
    apiRequest(API_ENDPOINTS.AUTH_REGISTER, { method: "POST", body: payload }),

  async login(payload) {
    const res = await apiRequest(API_ENDPOINTS.AUTH_LOGIN, { method: "POST", body: payload });
    if (res?.data?.token) setAuthToken(res.data.token);
    return res;
  },

  logout: () => setAuthToken(null),
};
