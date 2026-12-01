import { ParticipanteNoFormulario, calcularDivisao } from './divisao';

const A = '01a22e15-0000-7000-8000-00000000000a';
const B = '01a22e15-0000-7000-8000-00000000000b';
const C = '01a22e15-0000-7000-8000-00000000000c';

function pessoa(id: string, dados: Partial<ParticipanteNoFormulario> = {}): ParticipanteNoFormulario {
  return { id, incluido: true, valor: '', porcentagem: '', ...dados };
}

const semNbsp = (texto: string) => texto.replaceAll(' ', ' ');

describe('calcularDivisao', () => {
  describe('igual', () => {
    it('divide entre os incluídos, com o centavo que sobra para o primeiro Id', () => {
      const r = calcularDivisao(10000, 'igual', [pessoa(C), pessoa(A), pessoa(B), pessoa('fora', { incluido: false })]);

      expect([...r.partes]).toEqual([
        [A, 3334],
        [B, 3333],
        [C, 3333],
      ]);
      expect(r.resumo).toBe('Dividido igualmente entre 3 pessoas.');
      expect(r.fracao).toBe(1);
      expect(semNbsp(r.soma)).toBe('R$ 100,00');
      expect(r.pronta).toBe(true);
    });

    it('pede o valor antes de dividir', () => {
      const r = calcularDivisao(null, 'igual', [pessoa(A)]);

      expect(r.resumo).toBe('Informe o valor da despesa para ver a divisão.');
      expect(r.pronta).toBe(false);
    });

    it('pede ao menos um participante', () => {
      const r = calcularDivisao(1000, 'igual', [pessoa(A, { incluido: false })]);

      expect(r.resumo).toBe('Escolha quem participa da despesa.');
      expect(r.situacao).toBe('falta');
      expect(r.pronta).toBe(false);
    });
  });

  describe('por valor', () => {
    it('diz quanto falta para fechar o total', () => {
      const r = calcularDivisao(10000, 'porValor', [pessoa(A, { valor: '60' }), pessoa(B, { valor: '30,00' })]);

      expect(semNbsp(r.soma)).toBe('R$ 90,00');
      expect(r.fracao).toBe(0.9);
      expect(semNbsp(r.resumo)).toBe('Faltam R$ 10,00 para fechar R$ 100,00.');
      expect(r.situacao).toBe('falta');
      expect(r.pronta).toBe(false);
    });

    it('diz quanto passou do total', () => {
      const r = calcularDivisao(10000, 'porValor', [pessoa(A, { valor: '70' }), pessoa(B, { valor: '35' })]);

      expect(semNbsp(r.resumo)).toBe('Passou R$ 5,00 de R$ 100,00.');
      expect(r.fracao).toBe(1.05);
      expect(r.situacao).toBe('passou');
    });

    it('fica pronta quando as partes fecham o total', () => {
      const r = calcularDivisao(41280, 'porValor', [
        pessoa(A, { valor: '98,50' }),
        pessoa(B, { valor: '126,30' }),
        pessoa(C, { valor: '188' }),
      ]);

      expect(semNbsp(r.resumo)).toBe('Fechou R$ 412,80.');
      expect([...r.partes.values()]).toEqual([9850, 12630, 18800]);
      expect(r.pronta).toBe(true);
    });

    it('aponta o valor inválido e não fica pronta com uma parte em branco', () => {
      const r = calcularDivisao(10000, 'porValor', [pessoa(A, { valor: '100' }), pessoa(B, { valor: 'abc' }), pessoa(C)]);

      expect(r.erros.get(B)).toBe('Use um valor como 12,50.');
      expect(r.erros.has(C)).toBe(false);
      expect(r.pronta).toBe(false);
    });

    it('ignora o valor de quem não participa', () => {
      const r = calcularDivisao(10000, 'porValor', [pessoa(A, { valor: '100' }), pessoa(B, { valor: '50', incluido: false })]);

      expect(r.pronta).toBe(true);
    });
  });

  describe('por porcentagem', () => {
    it('diz quanto falta para 100%', () => {
      const r = calcularDivisao(10000, 'porPorcentagem', [pessoa(A, { porcentagem: '50' }), pessoa(B, { porcentagem: '33,33' })]);

      expect(r.soma).toBe('83,33%');
      expect(r.resumo).toBe('Faltam 16,67% para fechar 100%.');
      expect(r.pronta).toBe(false);
    });

    it('com 100%, mostra a prévia exata, com a sobra para quem perdeu mais no arredondamento', () => {
      const r = calcularDivisao(9999, 'porPorcentagem', [pessoa(A, { porcentagem: '66,67' }), pessoa(B, { porcentagem: '33,33' })]);

      expect(r.resumo).toBe('Fechou 100%.');
      expect([...r.partes]).toEqual([
        [A, 6666],
        [B, 3333],
      ]);
      expect([...r.pontosBase.values()]).toEqual([6667, 3333]);
      expect(r.pronta).toBe(true);
    });

    it('recusa porcentagem zero ou acima de 100', () => {
      const r = calcularDivisao(10000, 'porPorcentagem', [pessoa(A, { porcentagem: '0' }), pessoa(B, { porcentagem: '101' })]);

      expect(r.erros.get(A)).toBe('Use de 0,01 a 100.');
      expect(r.erros.get(B)).toBe('Use de 0,01 a 100.');
      expect(r.pronta).toBe(false);
    });
  });
});
