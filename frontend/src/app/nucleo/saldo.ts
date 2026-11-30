/** Saldo positivo: tem a receber. Negativo: deve. Zero: quite. */
export type Situacao = 'deve' | 'recebe' | 'quite';

export function situacaoDoSaldo(saldoCentavos: number): Situacao {
  return saldoCentavos < 0 ? 'deve' : saldoCentavos > 0 ? 'recebe' : 'quite';
}

export interface Totais {
  /** Soma do que a pessoa deve nos grupos em que está devendo (positivo). */
  deve: number;
  /** Soma do que ela tem a receber nos grupos em que tem a receber. */
  recebe: number;
}

/**
 * Totais de todos os grupos. As duas somas ficam separadas, sem compensar uma com a outra:
 * o que a turma da viagem deve não paga o que você deve no grupo da casa.
 */
export function somarSaldos(saldos: readonly number[]): Totais {
  return saldos.reduce(
    (totais, saldo) =>
      saldo < 0 ? { ...totais, deve: totais.deve - saldo } : { ...totais, recebe: totais.recebe + saldo },
    { deve: 0, recebe: 0 },
  );
}
