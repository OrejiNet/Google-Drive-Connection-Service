import { HttpClient, HttpParams, HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthService } from './auth.service';

export interface InitResponse {
  authorizationUrl: string;
}

export interface DriveFile {
  id: string | null;
  name: string | null;
  mimeType: string | null;
  size: number | null;
  modifiedTime: string | null;
}

export interface FilePage {
  files: DriveFile[];
  nextPageToken: string | null;
}

@Injectable({ providedIn: 'root' })
export class ConnectorService {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);

  // Google OAuth — consent / token lifecycle.
  private readonly authBase = `${environment.apiBaseUrl}/api/v1/auth/google`;
  // Google Drive — file listing and retrieval.
  private readonly driveBase = `${environment.apiBaseUrl}/api/v1/drive`;

  /** Asks the backend for the Google consent URL (sends the user's token in the Authorization header). */
  init(): Observable<InitResponse> {
    const token = this.auth.token();
    const headers = token ? { Authorization: `Bearer ${token}` } : undefined;
    return this.http.get<InitResponse>(`${this.authBase}/init`, { headers });
  }

  /** Revokes the connected Google credential. */
  revoke(): Observable<{ revoked: boolean }> {
    return this.http.post<{ revoked: boolean }>(`${this.authBase}/revoke`, {});
  }

  /** Lists one page of files. With parentId, lists only that folder's direct children. */
  listFiles(parentId?: string, pageToken?: string, pageSize = 10): Observable<FilePage> {
    let params = new HttpParams().set('pageSize', pageSize);
    if (parentId) {
      params = params.set('parentId', parentId);
    }
    if (pageToken) {
      params = params.set('pageToken', pageToken);
    }
    return this.http.get<FilePage>(`${this.driveBase}/files`, { params });
  }

  /** Downloads a regular (binary) file as a blob, keeping the response headers for the filename. */
  downloadFile(fileId: string): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.driveBase}/files/${fileId}/download`, {
      observe: 'response',
      responseType: 'blob'
    });
  }

  /** Exports a Google Workspace file to the given MIME type as a blob. */
  exportFile(fileId: string, mimeType: string): Observable<HttpResponse<Blob>> {
    const params = new HttpParams().set('mimeType', mimeType);
    return this.http.get(`${this.driveBase}/files/${fileId}/export`, {
      observe: 'response',
      responseType: 'blob',
      params
    });
  }
}
