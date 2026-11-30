import { Atividade, Despesa } from './api';
import { montarHistorico } from './historico';

const EU = 'eu';
const BRUNO = 'bruno';
const CARLA = 'carla';

function atividade(dados: Partial<Atividade>): Atividade {
  return {
    tipo: 'despesa',
    id: 'a',
    data: '2026-11-27',
    criadoEm: '2026-11-27T12:00:00Z',
    valorCentavos: 0,
    descricao: null,
    deId: BRUNO,
    deNome: 'Bruno',
    paraId: null,
    paraNome: null,
    ...dados,
  };
}

function despesa(id: string, pagoPorId: string, valor: number, partes: Record<string, number>): Despesa {
  return {
    id,
    descricao: id,
    valorCentavos: valor,
    pagoPorId,
    tipoDivisao: 'igual',
    data: '2026-11-27',
    criadoEm: '2026-11-27T12:00:00Z',
    partes: Object.entries(partes).map(([usuarioId, valorCentavos]) => ({ usuarioId, valorCentavos, porcentagem: null })),
  };
}

/** Os textos de um item, com espaço comum no lugar do que não quebra a linha. */
const semNbsp = (texto: string | undefined) => texto?.replaceAll(' ', ' ');

describe('montarHistorico', () => {
  it('mostra quanto você emprestou numa despesa que você pagou', () => {
    const [item] = montarHistorico(
      [atividade({ id: 'mercado', descricao: 'Mercado', deId: EU, deNome: 'Ana', valorCentavos: 38745 })],
      [despesa('mercado', EU, 38745, { [EU]: 9687, [BRUNO]: 9686, [CARLA]: 19372 })],
      EU,
    );

    expect(item.titulo).toBe('Mercado');
    expect(item.detalhe).toBe('Você pagou');
    expect(semNbsp(item.paraVoce?.texto)).toBe('você emprestou R$ 290,58');
    expect(item.paraVoce?.situacao).toBe('recebe');
  });

  it('mostra a sua parte numa despesa que outra pessoa pagou', () => {
    const [item] = montarHistorico(
      [atividade({ id: 'jantar', descricao: 'Jantar', valorCentavos: 41280 })],
      [despesa('jantar', BRUNO, 41280, { [EU]: 9850, [BRUNO]: 31430 })],
      EU,
    );

    expect(item.detalhe).toBe('Bruno pagou');
    expect(semNbsp(item.paraVoce?.texto)).toBe('sua parte: R$ 98,50');
    expect(item.paraVoce?.situacao).toBe('deve');
  });

  it('diz quando você não participou ou pagou só a sua parte', () => {
    const itens = montarHistorico(
      [
        atividade({ id: 'barco', descricao: 'Barco' }),
        atividade({ id: 'cafe', descricao: 'Café', deId: EU, deNome: 'Ana' }),
      ],
      [despesa('barco', BRUNO, 1000, { [BRUNO]: 500, [CARLA]: 500 }), despesa('cafe', EU, 800, { [EU]: 800 })],
      EU,
    );

    expect(itens.map((i) => i.paraVoce)).toEqual([
      { texto: 'você não participou', situacao: 'quite' },
      { texto: 'só a sua parte', situacao: 'quite' },
    ]);
  });

  it('escreve os pagamentos com "você" no lugar do seu nome', () => {
    const itens = montarHistorico(
      [
        atividade({ tipo: 'pagamento', id: 'p1', deId: CARLA, deNome: 'Carla', paraId: EU, paraNome: 'Ana', valorCentavos: 500 }),
        atividade({ tipo: 'pagamento', id: 'p2', deId: EU, deNome: 'Ana', paraId: BRUNO, paraNome: 'Bruno', valorCentavos: 700 }),
      ],
      [],
      EU,
    );

    expect(itens.map((i) => i.titulo)).toEqual(['Carla pagou para você', 'Você pagou para Bruno']);
    expect(itens.every((i) => i.detalhe === 'Pagamento' && i.paraVoce === null)).toBe(true);
  });

  it('mostra a data só no primeiro item de cada dia', () => {
    const itens = montarHistorico(
      [
        atividade({ tipo: 'pagamento', id: '1', data: '2026-11-27', paraId: EU, paraNome: 'Ana' }),
        atividade({ tipo: 'pagamento', id: '2', data: '2026-11-27', paraId: EU, paraNome: 'Ana' }),
        atividade({ tipo: 'pagamento', id: '3', data: '2026-11-22', paraId: EU, paraNome: 'Ana' }),
      ],
      [],
      EU,
    );

    expect(itens.map((i) => i.mostrarData)).toEqual([true, false, true]);
  });
});
