import { situacaoDoSaldo, somarSaldos } from './saldo';

describe('situacaoDoSaldo', () => {
  it.each([
    [-1, 'deve'],
    [1, 'recebe'],
    [0, 'quite'],
  ])('saldo %i: %s', (saldo, situacao) => {
    expect(situacaoDoSaldo(saldo)).toBe(situacao);
  });
});

describe('somarSaldos', () => {
  it('soma separado o que deve e o que tem a receber', () => {
    expect(somarSaldos([-29152, 5000, 0, -848, 1000])).toEqual({ deve: 30000, recebe: 6000 });
  });

  it('dá zero nos dois lados sem grupos', () => {
    expect(somarSaldos([])).toEqual({ deve: 0, recebe: 0 });
  });
});
