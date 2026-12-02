import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { filter } from 'rxjs';
import { VINTED_PROFILE_URL } from '../../core/config/shop.config';
import { AdminAuthService } from '../../core/services/admin-auth-service';

@Component({
  selector: 'app-nav-bar',
  imports: [MatIconModule, RouterLink, RouterLinkActive, MatButtonModule],
  templateUrl: './nav-bar.html',
  styleUrl: './nav-bar.scss',
})
export class NavBar {
  private router = inject(Router);
  protected auth = inject(AdminAuthService);

  protected readonly vintedUrl = VINTED_PROFILE_URL;

  // Menu mobile (hamburger)
  mobileMenuOpen = signal(false);

  announcement = 'Soins marocains 100 % naturels · Commande via Vinted';

  constructor() {
    // Referme le menu mobile à chaque navigation
    this.router.events
      .pipe(filter(event => event instanceof NavigationEnd))
      .subscribe(() => this.mobileMenuOpen.set(false));
  }

  toggleMobileMenu() {
    this.mobileMenuOpen.update(open => !open);
  }

  // Recherche rapide : /shop?search=...
  search(term: string) {
    const value = term.trim();
    this.router.navigate(['/shop'], { queryParams: value ? { search: value } : {} });
  }

  logout() {
    this.auth.logout().subscribe(() => {
      if (this.router.url.startsWith('/admin')) this.router.navigateByUrl('/');
    });
  }
}
