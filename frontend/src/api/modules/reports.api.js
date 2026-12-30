import { apiRequest } from "../apiClient";
import { API_ENDPOINTS } from "../endpoints";

export const reportsApi = {
  getSummaryReport: (startDate, endDate) =>
    apiRequest(API_ENDPOINTS.REPORTS_SUMMARY, { query: { startDate, endDate } }),
};
