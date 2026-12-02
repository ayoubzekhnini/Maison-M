import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatIcon } from '@angular/material/icon';
import { MatProgressSpinner } from '@angular/material/progress-spinner';
import { Meta } from '@angular/platform-browser';
import { Router } from '@angular/router';
import { AdminAuthService } from '../../../core/services/admin-auth-service';

@Component({
  selector: 'app-admin-login',
  imports: [ReactiveFormsModule, MatIcon, MatProgressSpinner],
  templateUrl: './admin-login.html',
})
export default class AdminLogin implements OnInit {
  private fb = inject(FormBuilder);
  private auth = inject(AdminAuthService);
  private router = inject(Router);
  private meta = inject(Meta);

  form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email, Validators.maxLength(254)]],
    password: ['', [Validators.required, Validators.maxLength(200)]],
  });

  isSubmitting = signal(false);
  errorMessage = signal<string | null>(null);
  showPassword = signal(false);

  ngOnInit(): void {
    // Cette page ne doit jamais apparaître dans Google
    this.meta.updateTag({ name: 'robots', content: 'noindex, nofollow' });
  }

  submit() {
    if (this.form.invalid || this.isSubmitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    const { email, password } = this.form.getRawValue();
    this.auth.login(email.trim(), password).subscribe({
      next: () => this.router.navigateByUrl('/admin', { replaceUrl: true }),
      error: (err: HttpErrorResponse) => {
        this.isSubmitting.set(false);
        this.form.controls.password.reset('');
        this.errorMessage.set(
          err.status === 429
            ? 'Trop de tentatives. Patientez quelques minutes avant de réessayer.'
            : err.status === 401
              ? 'Identifiants incorrects.'
              : 'Connexion impossible pour le moment. Réessayez dans un instant.'
        );
      },
    });
  }
}
