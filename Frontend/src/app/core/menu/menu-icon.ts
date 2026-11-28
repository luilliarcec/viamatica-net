import { Pipe, PipeTransform } from '@angular/core';

/**
 * Equivalencias para íconos guardados con la nomenclatura de PrimeIcons (`pi pi-home`).
 * La tabla `menu` puede guardar directamente el nombre de Material Symbols (`home`).
 */
const PRIME_TO_MATERIAL: Record<string, string> = {
  home: 'home',
  'chart-bar': 'monitoring',
  'chart-line': 'monitoring',
  'chart-pie': 'pie_chart',
  users: 'group',
  user: 'person',
  'user-plus': 'person_add',
  box: 'point_of_sale',
  inbox: 'point_of_sale',
  desktop: 'point_of_sale',
  ticket: 'confirmation_number',
  list: 'list',
  'list-check': 'checklist',
  calendar: 'event',
  wallet: 'account_balance_wallet',
  'money-bill': 'payments',
  'credit-card': 'credit_card',
  'id-card': 'badge',
  briefcase: 'work',
  cog: 'settings',
  sitemap: 'account_tree',
  'address-book': 'contacts',
};

/** Convierte el ícono de una opción de menú en el nombre de Material Symbols. */
export function toMaterialIcon(icon: string | null | undefined): string {
  const value = (icon ?? '').trim();
  if (!value) {
    return 'chevron_right';
  }
  const prime = /(?:^|\s)pi-([a-z0-9-]+)/.exec(value);
  if (prime) {
    const name = prime[1];
    return PRIME_TO_MATERIAL[name] ?? name.replaceAll('-', '_');
  }
  return value.replaceAll('-', '_');
}

@Pipe({ name: 'menuIcon' })
export class MenuIconPipe implements PipeTransform {
  transform(icon: string | null | undefined): string {
    return toMaterialIcon(icon);
  }
}
