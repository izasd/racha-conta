import {
  dividirIgual,
  dividirPorPorcentagem,
  formatarNumero,
  formatarPorcentagem,
  formatarReais,
  lerPorcentagem,
  lerReais,
} from './dinheiro';

// Ids no formato da API (UUID versão 7, em minúsculas), já em ordem.
const A = '01a22e15-4255-7da1-b1ba-f2b3089c125a';
const B = '01a22e15-4256-70be-9bfe-3ce69dcad254';
const C = '01a22e15-4256-7275-b051-a462511c8586';
const D = '01a22e15-4256-7fae-b145-582e15e32d80';

describe('formatarReais', () => {
  it.each([
    [0, 'R$ 0,00'],
    [5, 'R$ 0,05'],
    [1250, 'R$ 12,50'],
    [123456, 'R$ 1.234,56'],
    [100000000, 'R$ 1.000.000,00'],
    [-5, '-R$ 0,05'],
    [-29152, '-R$ 291,52'],
  ])('%i centavos vira %s', (centavos, esperado) => {
    // O espaço depois de "R$" não quebra a linha.
    expect(formatarReais(centavos)).toBe(esperado.replace(' ', ' '));
  });
});

describe('formatarNumero', () => {
  it('formata sem "R$", para preencher um campo', () => {
    expect(formatarNumero(123456)).toBe('1.234,56');
  });
});

describe('lerReais', () => {
  it.each([
    ['12,50', 1250],
    ['12,5', 1250],
    ['0,01', 1],
    ['1234', 123400],
    ['1.234,56', 123456],
    ['1.234.567,89', 123456789],
    ['R$ 1.234,56', 123456],
    [' 98,50 ', 9850],
    ['12.50', 1250],
    ['12.5', 1250],
    ['1.234', 123400],
  ])('lê "%s" como %i centavos', (texto, centavos) => {
    expect(lerReais(texto)).toBe(centavos);
  });

  it.each(['', 'abc', '12,345', '-5', '1,2,3', '12.34.5', ',50', '1.23,00', '12,'])('recusa "%s"', (texto) => {
    expect(lerReais(texto)).toBeNull();
  });
});

describe('formatarPorcentagem', () => {
  it.each([
    [3333, '33,33%'],
    [10000, '100%'],
    [2000, '20%'],
    [1250, '12,5%'],
    [1, '0,01%'],
  ])('%i pontos-base vira %s', (pontos, esperado) => {
    expect(formatarPorcentagem(pontos)).toBe(esperado);
  });
});

describe('lerPorcentagem', () => {
  it.each([
    ['33,33', 3333],
    ['33.33', 3333],
    ['50', 5000],
    ['12,5', 1250],
    ['20%', 2000],
    ['100', 10000],
  ])('lê "%s" como %i pontos-base', (texto, pontos) => {
    expect(lerPorcentagem(texto)).toBe(pontos);
  });

  it.each(['', 'abc', '33,333', '-10', '1000'])('recusa "%s"', (texto) => {
    expect(lerPorcentagem(texto)).toBeNull();
  });
});

describe('dividirIgual', () => {
  it('dá o centavo que sobra ao primeiro na ordem dos Ids, como a API', () => {
    const partes = dividirIgual(10000, [C, A, B]);

    expect(partes.get(A)).toBe(3334);
    expect(partes.get(B)).toBe(3333);
    expect(partes.get(C)).toBe(3333);
  });

  it('ordena os Ids como o Guid do .NET, e não na ordem em que chegam', () => {
    // Dois centavos de sobra: vão para A e B, os dois primeiros Ids (B, "70be", vem antes de
    // C, "7275"; o Guid.CompareTo do .NET dá a mesma ordem).
    const partes = dividirIgual(38746, [D, C, B, A]);

    expect([partes.get(A), partes.get(B), partes.get(C), partes.get(D)]).toEqual([9687, 9687, 9686, 9686]);
  });

  it('não divide entre ninguém', () => {
    expect(dividirIgual(1000, []).size).toBe(0);
  });
});

describe('dividirPorPorcentagem', () => {
  it('soma sempre o total, com a sobra para quem perdeu mais no arredondamento', () => {
    // 66,67% de R$ 99,99 = 6666,3333 e 33,33% = 3332,6667: o centavo vai para o segundo.
    const partes = dividirPorPorcentagem(9999, new Map([[A, 6667], [B, 3333]]));

    expect(partes.get(A)).toBe(6666);
    expect(partes.get(B)).toBe(3333);
  });

  it('desempata pela ordem dos Ids', () => {
    const partes = dividirPorPorcentagem(10001, new Map([[B, 5000], [A, 5000]]));

    expect(partes.get(A)).toBe(5001);
    expect(partes.get(B)).toBe(5000);
  });

  it('fecha a soma em qualquer divisão sorteada', () => {
    for (let i = 0; i < 500; i++) {
      const total = Math.floor(Math.random() * 1_000_000) + 1;
      const corte = Math.floor(Math.random() * 9_999) + 1;
      const partes = dividirPorPorcentagem(total, new Map([[A, corte], [B, 10_000 - corte]]));

      expect(partes.get(A)! + partes.get(B)!).toBe(total);
    }
  });
});
