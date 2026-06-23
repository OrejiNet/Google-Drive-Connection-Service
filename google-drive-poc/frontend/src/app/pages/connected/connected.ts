import { HttpResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ConnectorService, DriveFile } from '../../services/connector.service';
import { ExportMime, GoogleMime } from '../../mime-types';

type ActionKind = 'download' | 'export' | 'folder' | 'none';
type BusyVariant = 'download' | 'office' | 'pdf';

interface Crumb {
  id: string | null;
  name: string;
  // Pagination state for this level, so navigating back restores the exact page the user was on.
  tokens: (string | null)[];
  pageIndex: number;
  nextToken: string | null;
}

@Component({
  selector: 'app-connected',
  imports: [RouterLink],
  templateUrl: './connected.html'
})
export class Connected implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly connector = inject(ConnectorService);

  // Google Workspace types that support /export. Folders, shortcuts, forms, etc. do NOT.
  private static readonly EXPORTABLE = new Set<string>([
    GoogleMime.Docs,
    GoogleMime.Sheets,
    GoogleMime.Slides,
    GoogleMime.Drawing
  ]);

  private readonly pageSize = 10;

  protected readonly status = signal<string | null>(null);
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly files = signal<DriveFile[]>([]);
  protected readonly busy = signal<string | null>(null);
  protected readonly actionError = signal<string | null>(null);
  protected readonly revoking = signal(false);

  // Folder navigation breadcrumb. First entry (id = null) is the flat top-level listing.
  protected readonly path = signal<Crumb[]>([this.rootCrumb()]);

  // Current view's live pagination (mirrors the top crumb; snapshotted when we descend).
  private readonly tokens = signal<(string | null)[]>([null]);
  protected readonly pageIndex = signal(0);
  protected readonly nextToken = signal<string | null>(null);

  protected readonly pdfMime = ExportMime.Pdf;

  ngOnInit(): void {
    const status = this.route.snapshot.queryParamMap.get('status');
    this.status.set(status);

    if (status === 'success') {
      this.loadFiles();
    }
  }

  /** Loads the first page of the current (top) folder, resetting its pagination. */
  protected loadFiles(): void {
    this.tokens.set([null]);
    this.pageIndex.set(0);
    this.nextToken.set(null);
    this.loadPage(null);
  }

  private loadPage(token: string | null): void {
    const current = this.path()[this.path().length - 1];
    this.loading.set(true);
    this.error.set(null);

    this.connector.listFiles(current.id ?? undefined, token ?? undefined, this.pageSize).subscribe({
      next: (page) => {
        this.files.set(page.files);
        this.nextToken.set(page.nextPageToken);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not list the files.');
        this.loading.set(false);
      }
    });
  }

  protected openFolder(file: DriveFile): void {
    if (!file.id) return;

    // Remember where we were in the current folder, then descend with fresh pagination.
    this.snapshotCurrentLevel();
    this.path.update((p) => [...p, { id: file.id, name: file.name ?? 'Folder', tokens: [null], pageIndex: 0, nextToken: null }]);
    this.tokens.set([null]);
    this.pageIndex.set(0);
    this.nextToken.set(null);
    this.loadPage(null);
  }

  protected goTo(index: number): void {
    this.path.update((p) => p.slice(0, index + 1));

    // Restore the pagination state saved for that level.
    const target = this.path()[index];
    this.tokens.set(target.tokens);
    this.pageIndex.set(target.pageIndex);
    this.nextToken.set(target.nextToken);
    this.loadPage(target.tokens[target.pageIndex] ?? null);
  }

  /** Goes up one folder level (to the parent), keeping the page you were on there. */
  protected goBack(): void {
    if (this.path().length <= 1) return;
    this.goTo(this.path().length - 2);
  }

  protected nextPage(): void {
    const token = this.nextToken();
    if (!token) return;

    const idx = this.pageIndex() + 1;
    this.tokens.update((arr) => {
      const copy = [...arr];
      copy[idx] = token;
      return copy;
    });
    this.pageIndex.set(idx);
    this.loadPage(token);
  }

  protected prevPage(): void {
    if (this.pageIndex() === 0) return;

    const idx = this.pageIndex() - 1;
    this.pageIndex.set(idx);
    this.loadPage(this.tokens()[idx]);
  }

  /** Binary download, Workspace export, folder navigation, or none (shortcuts/forms). */
  protected actionKind(mimeType: string | null): ActionKind {
    if (!mimeType) return 'download';
    if (mimeType === GoogleMime.Folder) return 'folder';
    if (Connected.EXPORTABLE.has(mimeType)) return 'export';
    if (mimeType.startsWith('application/vnd.google-apps.')) return 'none';
    return 'download';
  }

  /** Native Office export target for a Workspace file (Docs→docx, Sheets→xlsx, Slides→pptx). */
  protected officeMime(mimeType: string | null): string {
    switch (mimeType) {
      case GoogleMime.Docs: return ExportMime.Docx;
      case GoogleMime.Sheets: return ExportMime.Xlsx;
      case GoogleMime.Slides: return ExportMime.Pptx;
      default: return ExportMime.Pdf;
    }
  }

  /** Maps a MIME type to a friendly icon + short label for the Type column. */
  protected typeInfo(mimeType: string | null): { icon: string; label: string } {
    if (!mimeType) return { icon: '📄', label: 'File' };
    if (mimeType === GoogleMime.Folder) return { icon: '📁', label: 'Folder' };
    if (mimeType.startsWith('image/')) return { icon: '🖼️', label: 'Image' };
    if (mimeType.startsWith('video/')) return { icon: '🎬', label: 'Video' };
    if (mimeType.startsWith('audio/')) return { icon: '🎵', label: 'Audio' };
    if (mimeType === 'application/pdf') return { icon: '📕', label: 'PDF' };
    if (mimeType === GoogleMime.Docs || mimeType === ExportMime.Docx || mimeType === 'application/msword')
      return { icon: '📘', label: 'Document' };
    if (mimeType === GoogleMime.Sheets || mimeType === ExportMime.Xlsx
      || mimeType === 'application/vnd.ms-excel' || mimeType === 'text/csv')
      return { icon: '📊', label: 'Spreadsheet' };
    if (mimeType === GoogleMime.Slides || mimeType === ExportMime.Pptx || mimeType === 'application/vnd.ms-powerpoint')
      return { icon: '📽️', label: 'Presentation' };
    if (mimeType === 'text/plain') return { icon: '📄', label: 'Text' };
    if (mimeType.includes('zip') || mimeType.includes('compressed')) return { icon: '🗜️', label: 'Archive' };
    return { icon: '📄', label: 'File' };
  }

  /** Human-readable file size (B / KB / MB / GB). */
  protected formatSize(bytes: number | null): string {
    if (bytes == null) return '—';
    if (bytes < 1024) return `${bytes} B`;

    const units = ['KB', 'MB', 'GB', 'TB'];
    let value = bytes / 1024;
    let i = 0;
    while (value >= 1024 && i < units.length - 1) {
      value /= 1024;
      i++;
    }
    return `${value.toFixed(1)} ${units[i]}`;
  }

  /** True while any action on this row is running (locks the row's buttons). */
  protected rowBusy(file: DriveFile): boolean {
    return this.busy()?.startsWith(`${file.id}__`) ?? false;
  }

  /** True for the exact button whose action is running (drives the spinner). */
  protected btnBusy(file: DriveFile, variant: BusyVariant): boolean {
    return this.busy() === `${file.id}__${variant}`;
  }

  protected download(file: DriveFile): void {
    if (!file.id) return;
    this.busy.set(`${file.id}__download`);
    this.actionError.set(null);

    this.connector.downloadFile(file.id).subscribe({
      next: (res) => {
        this.save(res, file.name ?? file.id!);
        this.busy.set(null);
      },
      error: () => {
        this.actionError.set(`Could not download "${file.name}".`);
        this.busy.set(null);
      }
    });
  }

  protected exportAs(file: DriveFile, mimeType: string): void {
    if (!file.id) return;
    const variant: BusyVariant = mimeType === ExportMime.Pdf ? 'pdf' : 'office';
    this.busy.set(`${file.id}__${variant}`);
    this.actionError.set(null);

    this.connector.exportFile(file.id, mimeType).subscribe({
      next: (res) => {
        this.save(res, file.name ?? file.id!);
        this.busy.set(null);
      },
      error: () => {
        this.actionError.set(`Could not export "${file.name}".`);
        this.busy.set(null);
      }
    });
  }

  /** Revokes the Google connection and returns to the connect screen. */
  protected revoke(): void {
    this.revoking.set(true);
    this.actionError.set(null);

    this.connector.revoke().subscribe({
      next: () => this.router.navigate(['/connect']),
      error: () => {
        this.actionError.set('Could not revoke access.');
        this.revoking.set(false);
      }
    });
  }

  /** Saves the current view's pagination into its breadcrumb entry before descending. */
  private snapshotCurrentLevel(): void {
    this.path.update((p) => {
      const copy = [...p];
      const last = copy.length - 1;
      copy[last] = {
        ...copy[last],
        tokens: this.tokens(),
        pageIndex: this.pageIndex(),
        nextToken: this.nextToken()
      };
      return copy;
    });
  }

  private rootCrumb(): Crumb {
    return { id: null, name: 'My Drive', tokens: [null], pageIndex: 0, nextToken: null };
  }

  private save(response: HttpResponse<Blob>, fallbackName: string): void {
    const filename = this.filenameFrom(response.headers.get('Content-Disposition'), fallbackName);
    const url = URL.createObjectURL(response.body!);

    const anchor = document.createElement('a');
    anchor.href = url;
    anchor.download = filename;
    anchor.click();

    URL.revokeObjectURL(url);
  }

  private filenameFrom(disposition: string | null, fallback: string): string {
    if (!disposition) return fallback;

    const utf8 = /filename\*=UTF-8''([^;]+)/i.exec(disposition);
    if (utf8) return decodeURIComponent(utf8[1]);

    const plain = /filename="?([^";]+)"?/i.exec(disposition);
    return plain ? plain[1] : fallback;
  }
}
