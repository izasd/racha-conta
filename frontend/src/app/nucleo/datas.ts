/** Data no formato do campo de data (aaaa-mm-dd), no fuso de quem está usando. */
export function dataLocal(data: Date): string {
  const doisDigitos = (n: number) => String(n).padStart(2, '0');
  return `${data.getFullYear()}-${doisDigitos(data.getMonth() + 1)}-${doisDigitos(data.getDate())}`;
}
