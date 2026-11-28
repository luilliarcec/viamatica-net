import { FormControl, FormGroup } from '@angular/forms';
import { AppValidators, controlError } from './app-validators';

function errorFor(validator: (control: FormControl) => unknown, value: string): string {
  const control = new FormControl(value, { validators: [validator as never] });
  return controlError(control);
}

describe('AppValidators', () => {
  describe('username', () => {
    it.each(['cajero01', 'Admin2026', 'a1234567', 'usuario12345678901ab'])('acepta %s', (value) => {
      expect(errorFor(AppValidators.username, value)).toBe('');
    });

    it.each([
      ['cajero1', 'Debe tener entre 8 y 20 caracteres.'],
      ['usuario123456789012345', 'Debe tener entre 8 y 20 caracteres.'],
      ['cajero_01', 'Solo se permiten letras y números, sin caracteres especiales.'],
      ['cajerouno', 'Debe contener al menos un número.'],
      ['12345678', 'Debe contener al menos una letra.'],
    ])('rechaza %s', (value, message) => {
      expect(errorFor(AppValidators.username, value)).toBe(message);
    });
  });

  describe('password', () => {
    it('acepta una contraseña válida', () => {
      expect(errorFor(AppValidators.password, 'Clave1234')).toBe('');
    });

    it.each([
      ['Clave12', 'Debe tener entre 8 y 30 caracteres.'],
      ['C1' + 'a'.repeat(29), 'Debe tener entre 8 y 30 caracteres.'],
      ['clave1234', 'Debe contener al menos una letra mayúscula.'],
      ['ClaveSegura', 'Debe contener al menos un número.'],
    ])('rechaza %s', (value, message) => {
      expect(errorFor(AppValidators.password, value)).toBe(message);
    });
  });

  describe('identification', () => {
    it.each(['0912345678', '0912345678001'])('acepta %s', (value) => {
      expect(errorFor(AppValidators.identification, value)).toBe('');
    });

    it.each([
      ['09123A5678', 'Solo se permiten números.'],
      ['091234567', 'Debe tener entre 10 y 13 dígitos.'],
      ['09123456780012', 'Debe tener entre 10 y 13 dígitos.'],
    ])('rechaza %s', (value, message) => {
      expect(errorFor(AppValidators.identification, value)).toBe(message);
    });
  });

  describe('phone', () => {
    it('acepta un celular que empieza con 09', () => {
      expect(errorFor(AppValidators.phone, '0991234567')).toBe('');
    });

    it.each([
      ['0812345678', 'Debe empezar con 09.'],
      ['09912345', 'Debe tener 10 dígitos.'],
      ['09-1234567', 'Solo se permiten números.'],
    ])('rechaza %s', (value, message) => {
      expect(errorFor(AppValidators.phone, value)).toBe(message);
    });
  });

  describe('lengthBetween', () => {
    const address = AppValidators.lengthBetween(20, 100);

    it('acepta textos dentro del rango', () => {
      expect(errorFor(address, 'Av. Principal 123 y Calle Secundaria')).toBe('');
    });

    it('ignora los espacios al medir', () => {
      expect(errorFor(address, '   Calle 1   ')).toBe('Debe tener entre 20 y 100 caracteres.');
    });
  });

  it('deja la obligatoriedad a Validators.required', () => {
    expect(errorFor(AppValidators.username, '')).toBe('');
  });

  it('matchFields detecta contraseñas distintas', () => {
    const group = new FormGroup(
      { password: new FormControl('Clave1234'), confirm: new FormControl('Clave12345') },
      { validators: [AppValidators.matchFields('password', 'confirm')] },
    );
    expect(controlError(group)).toBe('Las contraseñas no coinciden.');

    group.controls.confirm.setValue('Clave1234');
    expect(group.valid).toBe(true);
  });

  it('dateRange rechaza una fecha inicial posterior a la final', () => {
    const group = new FormGroup(
      { from: new FormControl(new Date(2026, 10, 7)), to: new FormControl(new Date(2026, 10, 1)) },
      { validators: [AppValidators.dateRange('from', 'to')] },
    );
    expect(controlError(group)).toBe('La fecha inicial no puede ser posterior a la final.');
  });
});

describe('controlError', () => {
  it('traduce los errores estándar de Angular', () => {
    const control = new FormControl('', { validators: [() => ({ required: true })] });
    expect(controlError(control)).toBe('Este campo es obligatorio.');
  });
});
