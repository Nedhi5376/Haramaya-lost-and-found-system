import { apiRequest } from "../apiClient";
import { API_ENDPOINTS } from "../endpoints";

export const foundItemsApi = {
  createFoundItem: (payload) =>
    apiRequest(API_ENDPOINTS.FOUND_ITEMS, { method: "POST", body: payload }),

  searchFoundItems: (query) =>
    apiRequest(API_ENDPOINTS.FOUND_ITEMS, { query }),
};
