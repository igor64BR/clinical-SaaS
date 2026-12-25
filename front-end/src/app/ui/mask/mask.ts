export type MaskKind = 'cpf' | 'cnpj' | 'phone' | 'cep' | 'date';

const MAX_DIGITS: Record<MaskKind, number> = { cpf: 11, cnpj: 14, phone: 11, cep: 8, date: 8 };

/** Formats the digits of `value` progressively for the given Brazilian mask. */
export function applyMask(kind: MaskKind, value: string): string {
  const d = value.replace(/\D/g, '').slice(0, MAX_DIGITS[kind]);
  switch (kind) {
    case 'cpf':
      return d
        .replace(/^(\d{3})(\d)/, '$1.$2')
        .replace(/^(\d{3})\.(\d{3})(\d)/, '$1.$2.$3')
        .replace(/^(\d{3})\.(\d{3})\.(\d{3})(\d)/, '$1.$2.$3-$4');
    case 'cnpj':
      return d
        .replace(/^(\d{2})(\d)/, '$1.$2')
        .replace(/^(\d{2})\.(\d{3})(\d)/, '$1.$2.$3')
        .replace(/^(\d{2})\.(\d{3})\.(\d{3})(\d)/, '$1.$2.$3/$4')
        .replace(/^(\d{2})\.(\d{3})\.(\d{3})\/(\d{4})(\d)/, '$1.$2.$3/$4-$5');
    case 'date':
      return d.replace(/^(\d{2})(\d)/, '$1/$2').replace(/^(\d{2})\/(\d{2})(\d)/, '$1/$2/$3');
    case 'cep':
      return d.replace(/^(\d{5})(\d)/, '$1-$2');
    case 'phone': {
      if (!d) return '';
      if (d.length <= 2) return `(${d}`;
      const split = d.length > 10 ? 7 : 6;
      const head = d.slice(2, split);
      const tail = d.slice(split);
      return `(${d.slice(0, 2)}) ${head}${tail ? `-${tail}` : ''}`;
    }
  }
}
