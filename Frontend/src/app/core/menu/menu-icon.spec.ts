import { toMaterialIcon } from './menu-icon';

describe('toMaterialIcon', () => {
  it('usa directamente un nombre de Material Symbols', () => {
    expect(toMaterialIcon('point_of_sale')).toBe('point_of_sale');
  });

  it('traduce la nomenclatura de PrimeIcons', () => {
    expect(toMaterialIcon('pi pi-home')).toBe('home');
    expect(toMaterialIcon('pi pi-users')).toBe('group');
    expect(toMaterialIcon('pi pi-chart-bar')).toBe('monitoring');
  });

  it('convierte guiones y usa un ícono por defecto', () => {
    expect(toMaterialIcon('pi pi-shopping-cart')).toBe('shopping_cart');
    expect(toMaterialIcon('')).toBe('chevron_right');
    expect(toMaterialIcon(null)).toBe('chevron_right');
  });
});
