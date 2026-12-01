import { corDoAvatar, iniciais } from './avatar';

describe('iniciais', () => {
  it.each([
    ['Ana Souza', 'AS'],
    ['Bruno', 'B'],
    ['  maria   da silva  ', 'MD'],
    ['Viagem para Floripa', 'VP'],
  ])('"%s" vira "%s"', (nome, esperado) => {
    expect(iniciais(nome)).toBe(esperado);
  });
});

describe('corDoAvatar', () => {
  it('dá sempre a mesma cor para o mesmo Id, entre as seis', () => {
    const id = '01a22e15-4256-7275-b051-a462511c8586';

    expect(corDoAvatar(id)).toBe(corDoAvatar(id));
    expect(corDoAvatar(id)).toBeGreaterThanOrEqual(0);
    expect(corDoAvatar(id)).toBeLessThan(6);
  });

  it('espalha Ids diferentes pelas cores', () => {
    const cores = new Set(Array.from({ length: 60 }, (_, i) => corDoAvatar(`01a22e15-4256-7275-b051-${String(i).padStart(12, '0')}`)));

    expect(cores.size).toBeGreaterThan(3);
  });
});
