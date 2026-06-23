import { Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { ConnectorService } from '../../services/connector.service';

@Component({
  selector: 'app-connect',
  imports: [],
  templateUrl: './connect.html'
})
export class Connect {
  private readonly connector = inject(ConnectorService);
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthService);

  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);

  connectGoogle(): void {
    this.loading.set(true);
    this.error.set(null);

    this.connector.init().subscribe({
      next: (res) => {
        // Full-page navigation to Google's consent screen (step 4 in the flow).
        window.location.href = res.authorizationUrl;
      },
      error: () => {
        this.error.set('Could not start the Google connection. Is the backend running at http://localhost:5080?');
        this.loading.set(false);
      }
    });
  }

  logout(): void {
    this.auth.logout();
    this.router.navigate(['/login']);
  }
}
