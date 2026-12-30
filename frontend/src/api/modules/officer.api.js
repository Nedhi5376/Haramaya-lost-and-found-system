import { apiRequest } from "../apiClient";
import { API_ENDPOINTS } from "../endpoints";

export const officerApi = {
  getPendingFoundItems: () => apiRequest(API_ENDPOINTS.OFFICER_PENDING_FOUND),

  verifyFoundItem: (id, storageBinCode) =>
    apiRequest(API_ENDPOINTS.verifyFoundItem(id), { method: "PATCH", body: { storageBinCode } }),

  rejectFoundItem: (id, rejectionNote) =>
    apiRequest(API_ENDPOINTS.rejectFoundItem(id), { method: "PATCH", body: { rejectionNote } }),

  getSuggestedMatches: (foundItemId) =>
    apiRequest(API_ENDPOINTS.suggestedMatches(foundItemId)),

  confirmMatch: (lostReportId, foundItemId) =>
    apiRequest(API_ENDPOINTS.OFFICER_MATCHES, { method: "POST", body: { lostReportId, foundItemId } }),

  getPendingClaims: () => apiRequest(API_ENDPOINTS.OFFICER_PENDING_CLAIMS),

  approveClaim: (id) =>
    apiRequest(API_ENDPOINTS.approveClaim(id), { method: "PATCH" }),

  rejectClaim: (id, rejectionReason) =>
    apiRequest(API_ENDPOINTS.rejectClaim(id), { method: "PATCH", body: { rejectionReason } }),

  recordHandover: (payload) =>
    apiRequest(API_ENDPOINTS.OFFICER_HANDOVERS, { method: "POST", body: payload }),
};
