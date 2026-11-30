const ACCESS_TOKEN_KEY = 'accessToken';
const REMEMBER_ME_KEY = 'rememberMe';

/*
 * Agreed with the project owner: "remember me" keeps the JWT in localStorage (backend issues a
 * longer-lived token for it); otherwise sessionStorage so the token is gone when the tab closes.
 * The backend has no cookie auth, so the token has to live client-side.
 */
export function getStoredToken(): string | null {
  return localStorage.getItem(ACCESS_TOKEN_KEY) ?? sessionStorage.getItem(ACCESS_TOKEN_KEY);
}

export function saveToken(token: string, rememberMe: boolean): void {
  clearStoredAuth();
  const storage = rememberMe ? localStorage : sessionStorage;
  storage.setItem(ACCESS_TOKEN_KEY, token);
  storage.setItem(REMEMBER_ME_KEY, String(rememberMe));
}

export function clearStoredAuth(): void {
  for (const storage of [localStorage, sessionStorage]) {
    storage.removeItem(ACCESS_TOKEN_KEY);
    storage.removeItem(REMEMBER_ME_KEY);
  }
}
