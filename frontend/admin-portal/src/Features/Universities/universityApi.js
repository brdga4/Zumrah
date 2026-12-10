import { apiRequest } from '../../api/apiClient';

const universitiesPath = '/api/admin/universities';

export function getAdminUniversities() {
  return apiRequest(universitiesPath);
}

export function saveUniversity(universityId, form) {
  return apiRequest(universityId ? `${universitiesPath}/${universityId}` : universitiesPath, {
    method: universityId ? 'PUT' : 'POST',
    body: form,
  });
}

export function getUniversityStats(universityId) {
  return apiRequest(`${universitiesPath}/${universityId}/stats`);
}

export function getUniversityAdmins(universityId) {
  return apiRequest(`${universitiesPath}/${universityId}/admins`);
}

export function createUniversityAdmin(universityId, form) {
  return apiRequest(`${universitiesPath}/${universityId}/admins`, { method: 'POST', body: form });
}

export function assignUniversityAdmin(universityId, adminId) {
  return apiRequest(`${universitiesPath}/${universityId}/admins/${adminId}`, { method: 'PUT' });
}
