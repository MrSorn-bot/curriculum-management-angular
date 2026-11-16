import { defineStore } from 'pinia'
import { authService } from '@/services/authService'
import { clearStoredAuth, getStoredToken, saveToken } from '@/services/authStorage'
import type {
  AuthUser,
  ChangePasswordRequest,
  LoginRequest,
  RegisterRequest,
  UpdateProfileRequest,
} from '@/models/auth'

interface AuthState {
  user: AuthUser | null
  accessToken: string | null
  loading: boolean
  initialized: boolean
}

export const useAuthStore = defineStore('auth', {
  state: (): AuthState => ({
    user: null,
    accessToken: getStoredToken(),
    loading: false,
    initialized: false,
  }),

  getters: {
    isLoggedIn: (state) => !!state.accessToken,

    roles: (state) => state.user?.roles ?? [],

    role: (state) => state.user?.roles?.[0] ?? null,

    isUser: (state) => state.user?.roles?.includes('User') ?? false,

    isStaff: (state) =>
      state.user?.roles?.includes('Staff') || state.user?.roles?.includes('Admin') || false,

    isAdmin: (state) => state.user?.roles?.includes('Admin') ?? false,
  },

  actions: {
    async login(payload: LoginRequest) {
      this.loading = true

      try {
        const response = await authService.login(payload)

        this.accessToken = response.data.token
        this.user = response.data.user

        saveToken(response.data.token, payload.rememberMe)
      } finally {
        this.loading = false
      }
    },

    async register(payload: RegisterRequest) {
      this.loading = true

      try {
        const response = await authService.register(payload)

        this.accessToken = response.data.token
        this.user = response.data.user

        saveToken(response.data.token, false)
      } finally {
        this.loading = false
      }
    },

    async fetchMe() {
      if (!this.accessToken) return

      const response = await authService.getMe()
      this.user = response.data
    },

    async initializeAuth() {
      if (this.initialized) return

      this.accessToken = getStoredToken()

      if (this.accessToken) {
        try {
          await this.fetchMe()
        } catch {
          this.logout()
        }
      }

      this.initialized = true
    },

    async updateProfile(payload: UpdateProfileRequest) {
      const response = await authService.updateProfile(payload)
      this.user = response.data
      return response.data
    },

    async changePassword(payload: ChangePasswordRequest) {
      await authService.changePassword(payload)
    },

    async uploadProfileImage(file: File) {
      const response = await authService.uploadProfileImage(file)
      if (this.user) this.user.profileImageUrl = response.data.profileImageUrl
    },

    async deleteProfileImage() {
      await authService.deleteProfileImage()
      if (this.user) this.user.profileImageUrl = null
    },

    logout() {
      this.user = null
      this.accessToken = null
      clearStoredAuth()
    },
  },
})
