import { apiRequest } from "../apiClient";
import { API_ENDPOINTS } from "../endpoints";

export const activityApi = {
  getMyActivity: () => apiRequest(API_ENDPOINTS.MY_ACTIVITY),
};
