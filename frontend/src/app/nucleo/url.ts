/** Para onde o login leva quando não há outro destino pedido. */
export const DESTINO_PADRAO = '/grupos';

/**
 * Destino depois do login: só aceita caminhos internos ("/convite/...") para que um link
 * malicioso como "/entrar?voltar=https://site-falso.com" não leve o usuário para fora do app.
 */
export function destinoSeguro(voltar: string | null | undefined): string {
  return voltar && voltar.startsWith('/') && !voltar.startsWith('//') && !voltar.startsWith('/\\')
    ? voltar
    : DESTINO_PADRAO;
}
