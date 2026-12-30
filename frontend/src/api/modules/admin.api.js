import { apiRequest } from "../apiClient";
import { API_ENDPOINTS } from "../endpoints";

export const adminApi = {
  getUsers: () => apiRequest(API_ENDPOINTS.ADMIN_USERS),

  updateUser: (id, payload) =>
    apiRequest(API_ENDPOINTS.adminUserById(id), { method: "PATCH", body: payload }),

  getCategories: () => apiRequest(API_ENDPOINTS.ADMIN_CATEGORIES),

  createCategory: (name) =>
    apiRequest(API_ENDPOINTS.ADMIN_CATEGORIES, { method: "POST", body: { name } }),

  updateCategory: (id, payload) =>
    apiRequest(API_ENDPOINTS.adminCategoryById(id), { method: "PUT", body: payload }),

  deleteCategory: (id) =>
    apiRequest(API_ENDPOINTS.adminCategoryById(id), { method: "DELETE" }),

  getLocations: () => apiRequest(API_ENDPOINTS.ADMIN_LOCATIONS),

  createLocation: (name) =>
    apiRequest(API_ENDPOINTS.ADMIN_LOCATIONS, { method: "POST", body: { name } }),

  updateLocation: (id, payload) =>
    apiRequest(API_ENDPOINTS.adminLocationById(id), { method: "PUT", body: payload }),

  deleteLocation: (id) =>
    apiRequest(API_ENDPOINTS.adminLocationById(id), { method: "DELETE" }),
};
