import { Injectable, computed, signal } from '@angular/core';

const TOKEN_KEY = 'poc_token';
const USER_KEY = 'poc_user';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly _token = signal<string | null>(localStorage.getItem(TOKEN_KEY));
  private readonly _username = signal<string | null>(localStorage.getItem(USER_KEY));

  readonly token = this._token.asReadonly();
  readonly username = this._username.asReadonly();
  readonly isAuthenticated = computed(() => this._token() !== null);

  login(username: string): void {
    // POC: fabricate a JWT-shaped token. A real flow obtains this from the identity provider.
    const fakeJwt = `poc.${btoa(username)}.token`;
    localStorage.setItem(TOKEN_KEY, fakeJwt);
    localStorage.setItem(USER_KEY, username);
    this._token.set(fakeJwt);
    this._username.set(username);
  }

  logout(): void {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
    this._token.set(null);
    this._username.set(null);
  }
}
