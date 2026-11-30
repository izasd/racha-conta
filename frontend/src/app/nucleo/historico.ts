import { Atividade, Despesa } from './api';
import { formatarReais } from './dinheiro';
import { Situacao } from './saldo';

export interface ItemDoHistorico {
  tipo: 'despesa' | 'pagamento';
  id: string;
  /** aaaa-mm-dd */
  data: string;
  /** Só no primeiro item de cada dia: a data aparece uma vez, como num caderno de contas. */
  mostrarData: boolean;
  titulo: string;
  /** Quem pagou ("Bruno pagou"), ou "Pagamento" num acerto entre duas pessoas. */
  detalhe: string;
  /** O que a despesa significa para quem está vendo, com a cor da situação. */
  paraVoce: { texto: string; situacao: Situacao } | null;
  valorCentavos: number;
}

/** "Você" no lugar do nome de quem está logado. */
function nome(id: string, nomeNaApi: string, euId: string, maiuscula: boolean): string {
  if (id !== euId) {
    return nomeNaApi;
  }
  return maiuscula ? 'Você' : 'você';
}

/**
 * Junta as atividades do grupo (já na ordem da API, da mais recente para a mais antiga) com as
 * partes das despesas, para dizer a cada um quanto a despesa pesou para ele.
 */
export function montarHistorico(
  atividades: readonly Atividade[],
  despesas: readonly Despesa[],
  euId: string,
): ItemDoHistorico[] {
  const despesasPorId = new Map(despesas.map((d) => [d.id, d]));

  return atividades.map((atividade, i) => {
    const mostrarData = i === 0 || atividades[i - 1].data !== atividade.data;
    const de = nome(atividade.deId, atividade.deNome, euId, true);

    if (atividade.tipo === 'pagamento') {
      const para = nome(atividade.paraId ?? '', atividade.paraNome ?? '', euId, false);
      return {
        tipo: 'pagamento',
        id: atividade.id,
        data: atividade.data,
        mostrarData,
        titulo: `${de} pagou para ${para}`,
        detalhe: 'Pagamento',
        paraVoce: null,
        valorCentavos: atividade.valorCentavos,
      };
    }

    return {
      tipo: 'despesa',
      id: atividade.id,
      data: atividade.data,
      mostrarData,
      titulo: atividade.descricao ?? '',
      detalhe: `${de} pagou`,
      paraVoce: oQueSignificaParaVoce(atividade, despesasPorId.get(atividade.id), euId),
      valorCentavos: atividade.valorCentavos,
    };
  });
}

function oQueSignificaParaVoce(
  atividade: Atividade,
  despesa: Despesa | undefined,
  euId: string,
): ItemDoHistorico['paraVoce'] {
  // A despesa pode ter sido lançada entre as duas consultas: sem as partes, não dá para dizer.
  if (!despesa) {
    return null;
  }

  const minhaParte = despesa.partes.find((p) => p.usuarioId === euId)?.valorCentavos ?? 0;

  if (atividade.deId === euId) {
    const emprestou = despesa.valorCentavos - minhaParte;
    return emprestou > 0
      ? { texto: `você emprestou ${formatarReais(emprestou)}`, situacao: 'recebe' }
      : { texto: 'só a sua parte', situacao: 'quite' };
  }

  return minhaParte > 0
    ? { texto: `sua parte: ${formatarReais(minhaParte)}`, situacao: 'deve' }
    : { texto: 'você não participou', situacao: 'quite' };
}
