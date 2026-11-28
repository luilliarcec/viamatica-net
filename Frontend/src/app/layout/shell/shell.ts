import { BreakpointObserver, Breakpoints } from '@angular/cdk/layout';
import { Component, computed, inject } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDividerModule } from '@angular/material/divider';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { MatMenuModule } from '@angular/material/menu';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSidenav, MatSidenavModule } from '@angular/material/sidenav';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { finalize, map } from 'rxjs';
import { AuthApi } from '../../core/auth/auth-api';
import { LOGIN_URL } from '../../core/auth/auth-guards';
import { SessionStore } from '../../core/auth/session-store';
import { MenuApi } from '../../core/menu/menu-api';
import { MenuIconPipe } from '../../core/menu/menu-icon';
import { Notifier } from '../../core/ui/notifier';

/** Estructura principal de la zona privada: barra superior, menú lateral (desde la BD) y contenido. */
@Component({
  selector: 'app-shell',
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    MatSidenavModule,
    MatToolbarModule,
    MatListModule,
    MatIconModule,
    MatButtonModule,
    MatMenuModule,
    MatDividerModule,
    MatTooltipModule,
    MatProgressSpinnerModule,
    MenuIconPipe,
  ],
  templateUrl: './shell.html',
  styleUrl: './shell.scss',
})
export class Shell {
  private readonly menuApi = inject(MenuApi);
  private readonly authApi = inject(AuthApi);
  private readonly router = inject(Router);
  private readonly notifier = inject(Notifier);
  protected readonly session = inject(SessionStore);

  protected readonly isHandset = toSignal(
    inject(BreakpointObserver)
      .observe([Breakpoints.XSmall, Breakpoints.Small])
      .pipe(map((state) => state.matches)),
    { initialValue: false },
  );

  protected readonly menu = rxResource({ stream: () => this.menuApi.load(), defaultValue: [] });
  protected readonly menuItems = computed(() => (this.menu.hasValue() ? this.menu.value() : []));

  protected readonly roleName = computed(() => this.session.user()?.role.name ?? '');
  protected readonly initials = computed(() => {
    const user = this.session.user();
    if (!user) {
      return '';
    }
    return `${user.firstName.charAt(0)}${user.lastName.charAt(0)}`.toUpperCase() || user.username.charAt(0).toUpperCase();
  });

  protected closeOnHandset(drawer: MatSidenav): void {
    if (this.isHandset()) {
      void drawer.close();
    }
  }

  protected logout(): void {
    this.authApi
      .logout()
      .pipe(
        finalize(() => {
          this.session.clear();
          this.notifier.success('Sesión cerrada correctamente.');
          void this.router.navigateByUrl(LOGIN_URL);
        }),
      )
      .subscribe({ error: () => undefined });
  }
}
