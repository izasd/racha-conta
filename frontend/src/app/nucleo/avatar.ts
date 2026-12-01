/** "Ana Souza" vira "AS"; "Bruno" vira "B". Só as duas primeiras palavras contam. */
export function iniciais(nome: string): string {
  return nome
    .trim()
    .split(/\s+/)
    .slice(0, 2)
    .map((palavra) => palavra.charAt(0).toUpperCase())
    .join('');
}

/**
 * Uma das seis cores de avatar, sempre a mesma para o mesmo Id: assim cada pessoa tem a
 * sua cor em todas as telas.
 */
export function corDoAvatar(id: string): number {
  let soma = 0;
  for (const letra of id) {
    soma = (soma * 31 + letra.charCodeAt(0)) % 1_000_003;
  }
  return soma % 6;
}
