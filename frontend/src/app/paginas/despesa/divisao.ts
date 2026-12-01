import { TipoDivisao } from '../../nucleo/api';
import {
  CEM_POR_CENTO,
  dividirIgual,
  dividirPorPorcentagem,
  formatarPorcentagem,
  formatarReais,
  lerPorcentagem,
  lerReais,
} from '../../nucleo/dinheiro';

export interface ParticipanteNoFormulario {
  id: string;
  incluido: boolean;
  /** O que a pessoa digitou no campo de valor (divisão por valor). */
  valor: string;
  /** O que a pessoa digitou no campo de porcentagem (divisão por porcentagem). */
  porcentagem: string;
}

/** Como está a soma: fechou, falta, passou, ou ainda não dá para dizer. */
export type SituacaoDaSoma = 'fechou' | 'falta' | 'passou' | 'neutra';

export interface ResultadoDaDivisao {
  /** Prévia da parte de cada participante incluído, em centavos (com a regra da API). */
  partes: Map<string, number>;
  /** Pontos-base de cada participante, na divisão por porcentagem. */
  pontosBase: Map<string, number>;
  /** A soma que aparece embaixo da lista. */
  soma: string;
  /** Quanto da soma já foi preenchido (1 = fechou; acima de 1, passou). Desenha a barra. */
  fracao: number;
  resumo: string;
  situacao: SituacaoDaSoma;
  /** Valor ou porcentagem inválidos, por participante. */
  erros: Map<string, string>;
  /** Tudo certo para enviar à API. */
  pronta: boolean;
}

/**
 * Calcula, enquanto a pessoa digita, a parte de cada um e se a soma fecha o total. A API
 * confere tudo de novo ao salvar; aqui é para mostrar o resultado antes.
 */
export function calcularDivisao(
  totalCentavos: number | null,
  tipo: TipoDivisao,
  participantes: readonly ParticipanteNoFormulario[],
): ResultadoDaDivisao {
  const incluidos = participantes.filter((p) => p.incluido);
  const resultado: ResultadoDaDivisao = {
    partes: new Map(),
    pontosBase: new Map(),
    soma: '',
    fracao: 0,
    resumo: '',
    situacao: 'neutra',
    erros: new Map(),
    pronta: false,
  };

  if (tipo === 'porValor') {
    let soma = 0;
    let todosValidos = incluidos.length > 0;
    for (const p of incluidos) {
      const valor = p.valor.trim() === '' ? null : lerReais(p.valor);
      if (valor === null || valor === 0) {
        todosValidos = false;
        if (p.valor.trim() !== '') {
          resultado.erros.set(p.id, 'Use um valor como 12,50.');
        }
        continue;
      }
      resultado.partes.set(p.id, valor);
      soma += valor;
    }
    resultado.soma = formatarReais(soma);
    const alvo = totalCentavos ?? 0;
    return fechar(resultado, totalCentavos, incluidos.length, soma, alvo, formatarReais(alvo), todosValidos, formatarReais);
  }

  if (tipo === 'porPorcentagem') {
    let soma = 0;
    let todosValidos = incluidos.length > 0;
    for (const p of incluidos) {
      const pontos = p.porcentagem.trim() === '' ? null : lerPorcentagem(p.porcentagem);
      if (pontos === null || pontos === 0 || pontos > CEM_POR_CENTO) {
        todosValidos = false;
        if (p.porcentagem.trim() !== '') {
          resultado.erros.set(p.id, 'Use de 0,01 a 100.');
        }
        continue;
      }
      resultado.pontosBase.set(p.id, pontos);
      soma += pontos;
    }

    if (totalCentavos !== null) {
      // Com 100% a prévia é exata; antes disso, cada parte é só a conta arredondada para baixo.
      resultado.partes =
        soma === CEM_POR_CENTO
          ? dividirPorPorcentagem(totalCentavos, resultado.pontosBase)
          : new Map([...resultado.pontosBase].map(([id, pontos]) => [id, Math.floor((totalCentavos * pontos) / CEM_POR_CENTO)]));
    }

    resultado.soma = formatarPorcentagem(soma);
    return fechar(resultado, totalCentavos, incluidos.length, soma, CEM_POR_CENTO, '100%', todosValidos, formatarPorcentagem);
  }

  // Divisão igual: a soma sempre fecha.
  if (totalCentavos !== null) {
    resultado.partes = dividirIgual(totalCentavos, incluidos.map((p) => p.id));
  }
  resultado.soma = totalCentavos === null ? '' : formatarReais(totalCentavos);
  if (totalCentavos === null || incluidos.length === 0) {
    return semBase(resultado, totalCentavos, incluidos.length);
  }

  resultado.fracao = 1;
  resultado.resumo = `Dividido igualmente entre ${incluidos.length} ${incluidos.length === 1 ? 'pessoa' : 'pessoas'}.`;
  resultado.situacao = 'fechou';
  resultado.pronta = true;
  return resultado;
}

/** Sem o valor da despesa ou sem participantes, não há soma para conferir. */
function semBase(resultado: ResultadoDaDivisao, totalCentavos: number | null, incluidos: number): ResultadoDaDivisao {
  resultado.resumo =
    incluidos === 0 ? 'Escolha quem participa da despesa.' : 'Informe o valor da despesa para ver a divisão.';
  resultado.situacao = incluidos === 0 ? 'falta' : 'neutra';
  return resultado;
}

/** Compara a soma com o alvo (o total, ou 100%) e escreve quanto falta ou passa. */
function fechar(
  resultado: ResultadoDaDivisao,
  totalCentavos: number | null,
  incluidos: number,
  soma: number,
  alvo: number,
  alvoTexto: string,
  todosValidos: boolean,
  formatar: (valor: number) => string,
): ResultadoDaDivisao {
  if (totalCentavos === null || incluidos === 0) {
    return semBase(resultado, totalCentavos, incluidos);
  }

  resultado.fracao = alvo > 0 ? soma / alvo : 0;
  const diferenca = alvo - soma;
  if (diferenca > 0) {
    resultado.resumo = `Faltam ${formatar(diferenca)} para fechar ${alvoTexto}.`;
    resultado.situacao = 'falta';
  } else if (diferenca < 0) {
    resultado.resumo = `Passou ${formatar(-diferenca)} de ${alvoTexto}.`;
    resultado.situacao = 'passou';
  } else {
    resultado.resumo = `Fechou ${alvoTexto}.`;
    resultado.situacao = 'fechou';
  }

  resultado.pronta = todosValidos && diferenca === 0;
  return resultado;
}
