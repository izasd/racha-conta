// Formatos das respostas da API (backend/src/RachaConta.Api). Valores em dinheiro sempre em
// centavos (R$ 12,50 = 1250). Saldo positivo: tem a receber; negativo: deve.

export interface Usuario {
  id: string;
  nome: string;
  email: string;
  /** Conta temporária de "entrar como visitante", apagada depois de 24 horas. */
  ehVisitante: boolean;
}

export interface LoginResposta {
  token: string;
  expiraEm: string;
  usuario: Usuario;
}

export interface GrupoResumo {
  id: string;
  nome: string;
  quantidadeDeMembros: number;
  /** Saldo de quem está logado neste grupo. */
  saldoCentavos: number;
}

export interface Membro {
  id: string;
  nome: string;
  entrouEm: string;
  saldoCentavos: number;
}

export interface Grupo {
  id: string;
  nome: string;
  codigoConvite: string;
  criadoPorId: string;
  criadoEm: string;
  /** Na ordem em que entraram no grupo. */
  membros: Membro[];
}

export type TipoDivisao = 'igual' | 'porValor' | 'porPorcentagem';

export interface Parte {
  usuarioId: string;
  valorCentavos: number;
  /** Só na divisão por porcentagem: a porcentagem informada (ex.: 33.33). */
  porcentagem: number | null;
}

export interface Despesa {
  id: string;
  descricao: string;
  valorCentavos: number;
  pagoPorId: string;
  tipoDivisao: TipoDivisao;
  /** Dia no formato aaaa-mm-dd. */
  data: string;
  criadoEm: string;
  partes: Parte[];
}

export interface ParticipantePedido {
  usuarioId: string;
  valorCentavos?: number;
  porcentagem?: number;
}

export interface SalvarDespesaPedido {
  descricao: string;
  valorCentavos: number;
  pagoPorId: string;
  data: string;
  tipoDivisao: TipoDivisao;
  participantes: ParticipantePedido[];
}

/** Um pagamento sugerido para o grupo ficar quite: "de" paga a "para". */
export interface Sugestao {
  deId: string;
  deNome: string;
  paraId: string;
  paraNome: string;
  valorCentavos: number;
}

export interface RegistrarPagamentoPedido {
  deId: string;
  paraId: string;
  valorCentavos: number;
  data: string;
}

/**
 * Uma linha do histórico. Numa despesa, "de" é quem pagou e há descrição; num pagamento,
 * "de" pagou a "para".
 */
export interface Atividade {
  tipo: 'despesa' | 'pagamento';
  id: string;
  data: string;
  criadoEm: string;
  valorCentavos: number;
  descricao: string | null;
  deId: string;
  deNome: string;
  paraId: string | null;
  paraNome: string | null;
}
