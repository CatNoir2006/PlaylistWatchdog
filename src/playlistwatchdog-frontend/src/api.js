import { reactive } from 'vue';

export const authState = reactive({
  securityEnabled: false,
  isAuthenticated: false,
  loading: true
});

const API_BASE = '/api';

export async function apiFetch(endpoint, options = {}) {
  options.credentials = 'include';
  
  if (options.body && !(options.body instanceof FormData)) {
    options.headers = {
      'Content-Type': 'application/json',
      ...options.headers
    };
    if (typeof options.body === 'object') {
      options.body = JSON.stringify(options.body);
    }
  }

  const response = await fetch(`${API_BASE}${endpoint}`, options);

  if (response.status === 401) {
    authState.isAuthenticated = false;
  }

  if (!response.ok) {
    let errMsg = `Server-Status: ${response.status}`;
    try {
      const errJson = await response.json();
      errMsg = errJson.error || errMsg;
    } catch (_) {}
    throw new Error(errMsg);
  }

  if (response.status === 204) return null;

  // If this is an attachment file download, return raw response so we can call .blob() on it
  const disposition = response.headers.get('content-disposition');
  if (disposition && disposition.indexOf('attachment') !== -1) {
    return response;
  }

  try {
    return await response.json();
  } catch (_) {
    return null;
  }
}

export async function checkAuthStatus() {
  try {
    authState.loading = true;
    const status = await apiFetch('/auth/status');
    authState.securityEnabled = status.securityEnabled;
    authState.isAuthenticated = status.isAuthenticated;
  } catch (err) {
    console.error('Failed to check auth status:', err);
  } finally {
    authState.loading = false;
  }
}
