import { API_ENDPOINTS } from '../constants'
import { apiClient } from './apiClient'

export const sessionsApi = {
  /** Ends every session of the signed-in account, this one included. */
  logoutEverywhere: () => apiClient.post<void>(API_ENDPOINTS.auth.logoutEverywhere, {}),
}
