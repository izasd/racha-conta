import { destinoSeguro } from './url';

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
