// Dinheiro sempre em centavos inteiros, como na API: nada de contas com casas decimais.

/** 100% em pontos-base (1 = 0,01%), como na API (Divisao.CemPorCento). */
export const CEM_POR_CENTO = 10_000;

/** O maior valor que a API aceita numa despesa ou pagamento: R$ 10.000.000,00. */
export const VALOR_MAXIMO_CENTAVOS = 1_000_000_000;

// Espaço que não quebra a linha entre "R$" e o número.
const ESPACO = ' ';

/** 123456 vira "R$ 1.234,56"; -5 vira "-R$ 0,05". */
export function formatarReais(centavos: number): string {
  const sinal = centavos < 0 ? '-' : '';
  return `${sinal}R$${ESPACO}${formatarNumero(Math.abs(centavos))}`;
}

/** 123456 vira "1.234,56": o valor sem "R$", para preencher um campo. */
export function formatarNumero(centavos: number): string {
  const reais = Math.trunc(centavos / 100);
  const resto = centavos % 100;
  const milhares = String(reais).replace(/\B(?=(\d{3})+(?!\d))/g, '.');
  return `${milhares},${String(resto).padStart(2, '0')}`;
}

/**
 * Lê um valor digitado em reais e devolve os centavos, ou null se não for um valor válido.
 * Aceita "12,50", "1.234,56", "R$ 1.234,56", "1234" e "12.5". Sem vírgula, um ponto seguido
 * de uma ou duas casas é tratado como separador decimal (quem digita "12.50" quer R$ 12,50).
 */
export function lerReais(texto: string): number | null {
  let limpo = texto.replace(/R\$/i, '').replace(/\s/g, '');

  if (!limpo.includes(',') && /^\d+\.\d{1,2}$/.test(limpo)) {
    limpo = limpo.replace('.', ',');
  }

  const partes = /^(\d{1,3}(?:\.\d{3})+|\d+)(?:,(\d{1,2}))?$/.exec(limpo);
  if (!partes) {
    return null;
  }

  const reais = Number(partes[1].replaceAll('.', ''));
  const centavos = Number((partes[2] ?? '').padEnd(2, '0'));
  const total = reais * 100 + centavos;

  return Number.isSafeInteger(total) ? total : null;
}

/** 3333 pontos-base vira "33,33%"; 10000 vira "100%"; 1250 vira "12,5%". */
export function formatarPorcentagem(pontosBase: number): string {
  const inteiro = Math.trunc(pontosBase / 100);
  const decimais = String(pontosBase % 100).padStart(2, '0').replace(/0+$/, '');
  return decimais ? `${inteiro},${decimais}%` : `${inteiro}%`;
}

/**
 * Lê uma porcentagem digitada ("33,33", "50", "12.5", "20%") e devolve os pontos-base, ou null
 * se não for um número com até duas casas decimais.
 */
export function lerPorcentagem(texto: string): number | null {
  const partes = /^(\d{1,3})(?:[.,](\d{1,2}))?$/.exec(texto.replace(/\s|%/g, ''));
  if (!partes) {
    return null;
  }

  return Number(partes[1]) * 100 + Number((partes[2] ?? '').padEnd(2, '0'));
}

/**
 * Ordem dos Ids igual à do Guid no .NET: os Ids vêm da API em minúsculas e no formato padrão,
 * e nesse formato comparar o texto dá a mesma ordem que comparar os números.
 */
function compararIds(a: string, b: string): number {
  return a < b ? -1 : a > b ? 1 : 0;
}

/**
 * Prévia da divisão igual, com a mesma regra da API (Divisao.DividirIgual): os centavos que
 * sobram vão para os primeiros participantes na ordem dos Ids.
 */
export function dividirIgual(totalCentavos: number, participantes: readonly string[]): Map<string, number> {
  const ordenados = [...participantes].sort(compararIds);
  const partes = new Map<string, number>();
  if (ordenados.length === 0) {
    return partes;
  }

  const base = Math.floor(totalCentavos / ordenados.length);
  const sobra = totalCentavos % ordenados.length;
  ordenados.forEach((id, i) => partes.set(id, base + (i < sobra ? 1 : 0)));
  return partes;
}

/**
 * Prévia da divisão por porcentagem, com a mesma regra da API (Divisao.TentarDividirPorPorcentagem):
 * cada parte é arredondada para baixo e os centavos que sobram vão para quem perdeu mais no
 * arredondamento (empate: ordem dos Ids). Só faz sentido quando as porcentagens somam 100%.
 */
export function dividirPorPorcentagem(totalCentavos: number, pontosBase: ReadonlyMap<string, number>): Map<string, number> {
  const calculadas = [...pontosBase].map(([id, pontos]) => ({
    id,
    // total ≤ 10^9 e pontos ≤ 10^4: o produto cabe com folga nos inteiros exatos do JavaScript.
    valor: Math.floor((totalCentavos * pontos) / CEM_POR_CENTO),
    resto: (totalCentavos * pontos) % CEM_POR_CENTO,
  }));

  let sobra = totalCentavos - calculadas.reduce((soma, parte) => soma + parte.valor, 0);
  for (const parte of [...calculadas].sort((a, b) => b.resto - a.resto || compararIds(a.id, b.id))) {
    if (sobra <= 0) {
      break;
    }
    parte.valor++;
    sobra--;
  }

  return new Map(calculadas.map((parte) => [parte.id, parte.valor]));
}
