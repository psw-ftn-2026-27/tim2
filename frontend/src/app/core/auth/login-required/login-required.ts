import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../auth';

// Shown by a module page in place of its content while no user is signed in.
@Component({
  imports: [RouterLink],
  selector: 'app-login-required',
  styleUrl: './login-required.scss',
  templateUrl: './login-required.html',
})
export class LoginRequired {
  private readonly auth = inject(Auth);

  protected remember(): void {
    this.auth.rememberCurrentPage();
  }
}
