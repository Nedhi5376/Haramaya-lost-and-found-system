import { apiRequest } from "../apiClient";
import { API_ENDPOINTS } from "../endpoints";

export const lostReportsApi = {
  createLostReport: (formData) =>
    apiRequest(API_ENDPOINTS.LOST_REPORTS, { method: "POST", body: formData, isFormData: true }),

  updateLostReport: (id, payload) =>
    apiRequest(API_ENDPOINTS.lostReportById(id), { method: "PUT", body: payload }),

  cancelLostReport: (id) =>
    apiRequest(API_ENDPOINTS.cancelLostReport(id), { method: "PATCH" }),
};
