import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-login',
  imports: [FormsModule],
  templateUrl: './login.html'
})
export class Login {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected username = 'demo.user';

  submit(): void {
    const name = this.username.trim();
    if (!name) return;

    this.auth.login(name);
    this.router.navigate(['/connect']);
  }
}
