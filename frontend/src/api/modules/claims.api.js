import { apiRequest } from "../apiClient";
import { API_ENDPOINTS } from "../endpoints";

export const claimsApi = {
  submitClaim: (payload) =>
    apiRequest(API_ENDPOINTS.CLAIMS, { method: "POST", body: payload }),
};
