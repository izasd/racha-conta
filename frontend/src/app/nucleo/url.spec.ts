import { codigoDoConvite, destinoSeguro, linkDoConvite } from './url';

describe('linkDoConvite', () => {
  it('monta o endereço da página de convite', () => {
    expect(linkDoConvite('T7HtbKtcwAKp', 'https://rachaconta.app')).toBe('https://rachaconta.app/convite/T7HtbKtcwAKp');
  });
});

describe('codigoDoConvite', () => {
  it.each([
    ['T7HtbKtcwAKp', 'T7HtbKtcwAKp'],
    ['  T7HtbKtcwAKp  ', 'T7HtbKtcwAKp'],
    ['https://rachaconta.app/convite/T7HtbKtcwAKp', 'T7HtbKtcwAKp'],
    ['http://localhost:4200/convite/T7HtbKtcwAKp/', 'T7HtbKtcwAKp'],
    ['https://rachaconta.app/convite/T7HtbKtcwAKp?utm=zap', 'T7HtbKtcwAKp'],
    ['/convite/T7HtbKtcwAKp', 'T7HtbKtcwAKp'],
  ])('lê "%s"', (texto, codigo) => {
    expect(codigoDoConvite(texto)).toBe(codigo);
  });

  it.each(['', 'abc', 'https://rachaconta.app/grupos', 'código com espaço', '../../api'])('recusa "%s"', (texto) => {
    expect(codigoDoConvite(texto)).toBeNull();
  });
});

describe('destinoSeguro', () => {
  it.each(['/grupos', '/convite/T7HtbKtcwAKp'])('aceita o caminho interno %s', (caminho) => {
    expect(destinoSeguro(caminho)).toBe(caminho);
  });

  it.each([null, undefined, '', 'https://site-falso.com', '//site-falso.com', '/\\site-falso.com', 'javascript:alert(1)'])(
    'troca %s pela lista de grupos',
    (destino) => {
      expect(destinoSeguro(destino)).toBe('/grupos');
    },
  );
});
