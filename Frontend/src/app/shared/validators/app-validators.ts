import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

/**
 * Validadores que replican las reglas de negocio de la API para avisar antes de enviar.
 * Cada error lleva su mensaje en español: `{ clave: { message } }`.
 */

type Rule = (value: string) => string | null;

function textOf(control: AbstractControl): string {
  const value: unknown = control.value;
  return typeof value === 'string' ? value : value == null ? '' : String(value);
}

/** Construye un validador que aplica las reglas en orden y devuelve el primer incumplimiento. */
function ruleValidator(key: string, rules: Rule[]): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = textOf(control);
    if (value === '') {
      return null; // La obligatoriedad la controla Validators.required.
    }
    for (const rule of rules) {
      const message = rule(value);
      if (message) {
        return { [key]: { message } };
      }
    }
    return null;
  };
}

const onlyDigits = /^\d+$/;

export const AppValidators = {
  /** Usuario: 8–20 caracteres, solo letras y números, con al menos una letra y un número. */
  username: ruleValidator('username', [
    (v) => (v.length < 8 || v.length > 20 ? 'Debe tener entre 8 y 20 caracteres.' : null),
    (v) => (/^[A-Za-z0-9]+$/.test(v) ? null : 'Solo se permiten letras y números, sin caracteres especiales.'),
    (v) => (/[A-Za-z]/.test(v) ? null : 'Debe contener al menos una letra.'),
    (v) => (/\d/.test(v) ? null : 'Debe contener al menos un número.'),
  ]),

  /** Contraseña: 8–30 caracteres, al menos una mayúscula y un número. */
  password: ruleValidator('password', [
    (v) => (v.length < 8 || v.length > 30 ? 'Debe tener entre 8 y 30 caracteres.' : null),
    (v) => (/[A-Z]/.test(v) ? null : 'Debe contener al menos una letra mayúscula.'),
    (v) => (/\d/.test(v) ? null : 'Debe contener al menos un número.'),
  ]),

  /** Identificación: solo números, entre 10 y 13 dígitos. */
  identification: ruleValidator('identification', [
    (v) => (onlyDigits.test(v) ? null : 'Solo se permiten números.'),
    (v) => (v.length < 10 || v.length > 13 ? 'Debe tener entre 10 y 13 dígitos.' : null),
  ]),

  /** Teléfono: solo números, 10 dígitos y que empiece con 09. */
  phone: ruleValidator('phone', [
    (v) => (onlyDigits.test(v) ? null : 'Solo se permiten números.'),
    (v) => (v.startsWith('09') ? null : 'Debe empezar con 09.'),
    (v) => (v.length !== 10 ? 'Debe tener 10 dígitos.' : null),
  ]),

  /** Longitud entre `min` y `max` ignorando espacios al inicio y al final. */
  lengthBetween(min: number, max: number): ValidatorFn {
    return ruleValidator('lengthBetween', [
      (v) => {
        const length = v.trim().length;
        return length < min || length > max ? `Debe tener entre ${min} y ${max} caracteres.` : null;
      },
    ]);
  },

  /** Valida que el control `confirmField` del grupo sea igual a `field`. */
  matchFields(field: string, confirmField: string): ValidatorFn {
    return (group: AbstractControl): ValidationErrors | null => {
      const confirm = group.get(confirmField);
      if (!confirm || textOf(confirm) === '') {
        return null;
      }
      return textOf(group.get(field) ?? confirm) === textOf(confirm)
        ? null
        : { mismatch: { message: 'Las contraseñas no coinciden.' } };
    };
  },

  /** Valida que la fecha `from` no sea posterior a `to` dentro de un grupo. */
  dateRange(fromField: string, toField: string): ValidatorFn {
    return (group: AbstractControl): ValidationErrors | null => {
      const from: unknown = group.get(fromField)?.value;
      const to: unknown = group.get(toField)?.value;
      if (!(from instanceof Date) || !(to instanceof Date)) {
        return null;
      }
      return from.getTime() > to.getTime()
        ? { dateRange: { message: 'La fecha inicial no puede ser posterior a la final.' } }
        : null;
    };
  },
} as const;

/** Devuelve el primer mensaje de error de un control (vacío si es válido). */
export function controlError(control: AbstractControl | null | undefined): string {
  const errors = control?.errors;
  if (!errors) {
    return '';
  }
  const [key, detail] = Object.entries(errors)[0] as [string, unknown];
  if (typeof detail === 'object' && detail !== null && 'message' in detail) {
    return String((detail as { message: unknown }).message);
  }
  switch (key) {
    case 'required':
      return 'Este campo es obligatorio.';
    case 'email':
      return 'Ingresa un correo válido.';
    case 'minlength':
      return `Debe tener al menos ${(detail as { requiredLength: number }).requiredLength} caracteres.`;
    case 'maxlength':
      return `Debe tener como máximo ${(detail as { requiredLength: number }).requiredLength} caracteres.`;
    case 'min':
      return `El valor mínimo es ${(detail as { min: number }).min}.`;
    case 'max':
      return `El valor máximo es ${(detail as { max: number }).max}.`;
    case 'matDatepickerParse':
      return 'Ingresa una fecha válida.';
    default:
      return 'El valor no es válido.';
  }
}
