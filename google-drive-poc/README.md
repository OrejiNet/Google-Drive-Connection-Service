# Google Drive Import POC

A small full-stack proof of concept that connects a Google account via OAuth2 and lets you browse
Google Drive, download binary files, and export Google Workspace files (Docs / Sheets / Slides).

## Stack
- **Backend:** .NET 10 Minimal API + Swagger — `backend/`
- **Frontend:** Angular 22 SPA — `frontend/`
- **Google API:** `Google.Apis.Drive.v3`

## Features
- OAuth2 authorization-code (web-server) flow: **connect** and **revoke**
- List files with **server-side pagination** (Google `pageToken`)
- **Folder navigation** (breadcrumb + back) that remembers the page per level
- **Download** binary files; **export** Workspace files to Office formats or PDF
- Type icons, human-readable sizes, per-action loading spinners

## Prerequisites
- .NET 10 SDK
- Node.js 20+ and npm
- A Google Cloud project with an OAuth client (see below)

## Google Cloud setup (one-time)
1. Create a project at <https://console.cloud.google.com>.
2. **APIs & Services → Library →** enable **Google Drive API**.
3. **OAuth consent screen:** pick *Internal* (Workspace) or *External* (then add your email as a test user).
4. **Credentials → Create OAuth client ID → Web application:**
   - Authorized redirect URI: `http://localhost:5080/api/v1/auth/google/callback`
   - Authorized JavaScript origin: `http://localhost:4200`
5. Copy the **Client ID** and **Client Secret**.

## Configure secrets (backend)
```bash
cd backend
dotnet user-secrets set "GoogleOAuth:ClientId" "<id>.apps.googleusercontent.com" --project src/GoogleDrivePoc
dotnet user-secrets set "GoogleOAuth:ClientSecret" "<secret>" --project src/GoogleDrivePoc
```
Non-secret defaults (scope, redirect URI, frontend URL) live in `appsettings.json`.

## Run
```bash
# Backend → http://localhost:5080  (Swagger at /swagger)
cd backend
dotnet run --project src/GoogleDrivePoc

# Frontend → http://localhost:4200  (separate terminal)
cd frontend
npm install
npm start
```
Open <http://localhost:4200> → sign in → **Connect Google** → consent → browse, download, export.

## API
**OAuth** — base `/api/v1/auth/google`
- `GET /init` → `{ authorizationUrl }`
- `GET /callback?code&state&error` → redirects back to the frontend
- `POST /revoke` → `{ revoked }`

**Drive files** — base `/api/v1/drive`
- `GET /files?parentId&pageToken&pageSize` → `{ files[], nextPageToken }`
- `GET /files/{id}/download` → file bytes
- `GET /files/{id}/export?mimeType=` → file bytes

## Notes
- The access token lasts ~1 h and is refreshed automatically via the refresh token.
- Folders have no content — they can't be downloaded, only traversed.
- Google Workspace files must be **exported** (not downloaded); `files.export` has a 10 MB limit.
- The requested scope is `drive.readonly` (read-only).

## License
MIT — do whatever you like.
