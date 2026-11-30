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

/** Endereço do convite para mandar à turma: abre o app e coloca a pessoa no grupo. */
export function linkDoConvite(codigo: string, origem = window.location.origin): string {
  return `${origem}/convite/${codigo}`;
}

/**
 * Código do convite a partir do que a pessoa colou: o link inteiro ("https://.../convite/abc")
 * ou só o código. Devolve null quando não parece um convite.
 */
export function codigoDoConvite(texto: string): string | null {
  const limpo = texto.trim();
  const codigo = /\/convite\/([^/?#\s]+)\/?(?:[?#].*)?$/.exec(limpo)?.[1] ?? limpo;
  return /^[A-Za-z0-9]{4,32}$/.test(codigo) ? codigo : null;
}
