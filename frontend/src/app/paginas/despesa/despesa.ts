import { HttpClient, httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { Icone } from '../../componentes/icone/icone';
import { Despesa, Grupo, ParticipantePedido, SalvarDespesaPedido, TipoDivisao } from '../../nucleo/api';
import { corDoAvatar, iniciais } from '../../nucleo/avatar';
import { dataLocal } from '../../nucleo/datas';
import {
  CEM_POR_CENTO,
  VALOR_MAXIMO_CENTAVOS,
  dividirIgual,
  formatarNumero,
  formatarPorcentagem,
  formatarReais,
  lerReais,
} from '../../nucleo/dinheiro';
import { lerErros } from '../../nucleo/erros';
import { Sessao } from '../../nucleo/sessao';
import { ParticipanteNoFormulario, calcularDivisao } from './divisao';

type Campo = 'descricao' | 'valor' | 'data' | 'pagoPorId' | 'participantes';

// As chaves de erro da API (ValidadorDeDespesa) e o campo do formulário de cada uma.
const CAMPOS_DA_API: Record<string, Campo> = {
  descricao: 'descricao',
  valorCentavos: 'valor',
  data: 'data',
  pagoPorId: 'pagoPorId',
  participantes: 'participantes',
  tipoDivisao: 'participantes',
};

/** Porcentagem para o campo, sem o "%": 3333 pontos-base viram "33,33". */
const porcentagemParaCampo = (pontosBase: number) => formatarPorcentagem(pontosBase).replace('%', '');

@Component({
  selector: 'app-despesa',
  imports: [RouterLink, Icone],
  templateUrl: './despesa.html',
  styleUrl: './despesa.css',
})
export class FormularioDeDespesa {
  /** Id do grupo (/grupos/:id/despesas/...). */
  readonly id = input.required<string>();
  /** Só na edição (/grupos/:id/despesas/:despesaId). */
  readonly despesaId = input<string>();

  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly euId = inject(Sessao).usuario()?.id ?? '';

  protected readonly grupo = httpResource<Grupo>(() => `/api/grupos/${this.id()}`);
  protected readonly despesa = httpResource<Despesa>(() =>
    this.despesaId() ? `/api/grupos/${this.id()}/despesas/${this.despesaId()}` : undefined,
  );

  protected readonly editando = computed(() => Boolean(this.despesaId()));
  protected readonly membros = computed(() => (this.grupo.hasValue() ? this.grupo.value().membros : []));
  protected readonly nomes = computed(
    () => new Map(this.membros().map((m) => [m.id, m.id === this.euId ? 'Você' : m.nome])),
  );

  // Campos do formulário.
  protected readonly descricao = signal('');
  protected readonly valor = signal('');
  protected readonly data = signal(dataLocal(new Date()));
  protected readonly pagoPorId = signal('');
  protected readonly tipo = signal<TipoDivisao>('igual');
  protected readonly participantes = signal<ParticipanteNoFormulario[]>([]);
  protected readonly pronto = signal(false);

  protected readonly totalCentavos = computed(() => lerReais(this.valor()));
  protected readonly divisao = computed(() => calcularDivisao(this.totalCentavos(), this.tipo(), this.participantes()));
  /** A barra enche até 100%; quando a soma passa do total, fica cheia e vermelha. */
  protected readonly larguraDaBarra = computed(() => Math.min(this.divisao().fracao, 1) * 100);

  // Os erros de cada campo aparecem depois da primeira tentativa de salvar.
  protected readonly tentouSalvar = signal(false);
  private readonly errosDaApi = signal<Partial<Record<Campo, string>>>({});
  protected readonly erroGeral = signal<string | null>(null);
  /** O que a divisão tem de errado já aparece na soma; aqui só o que a API recusar. */
  protected readonly erroDaApiNosParticipantes = computed(() => this.errosDaApi().participantes ?? null);
  protected readonly salvando = signal(false);
  protected readonly confirmandoExclusao = signal(false);

  protected readonly reais = formatarReais;
  protected readonly iniciais = iniciais;
  protected readonly cor = corDoAvatar;
  protected readonly tipos: { valor: TipoDivisao; nome: string }[] = [
    { valor: 'igual', nome: 'Igual' },
    { valor: 'porValor', nome: 'Por valor' },
    { valor: 'porPorcentagem', nome: 'Por porcentagem' },
  ];

  constructor() {
    // Preenche o formulário uma vez, quando o grupo (e a despesa, na edição) chegam da API.
    effect(() => {
      if (this.pronto() || !this.grupo.hasValue() || (this.despesaId() && !this.despesa.hasValue())) {
        return;
      }
      const grupo = this.grupo.value();
      const despesa = this.despesaId() ? this.despesa.value() : undefined;
      untracked(() => this.preencher(grupo, despesa));
    });
  }

  private preencher(grupo: Grupo, despesa: Despesa | undefined): void {
    const partes = new Map(despesa?.partes.map((p) => [p.usuarioId, p]));

    this.participantes.set(
      grupo.membros.map((m) => {
        const parte = partes.get(m.id);
        return {
          id: m.id,
          incluido: despesa ? parte !== undefined : true,
          valor: despesa?.tipoDivisao === 'porValor' && parte ? formatarNumero(parte.valorCentavos) : '',
          porcentagem:
            despesa?.tipoDivisao === 'porPorcentagem' && parte?.porcentagem != null
              ? porcentagemParaCampo(Math.round(parte.porcentagem * 100))
              : '',
        };
      }),
    );

    if (despesa) {
      this.descricao.set(despesa.descricao);
      this.valor.set(formatarNumero(despesa.valorCentavos));
      this.data.set(despesa.data);
      this.pagoPorId.set(despesa.pagoPorId);
      this.tipo.set(despesa.tipoDivisao);
    } else {
      this.pagoPorId.set(grupo.membros.some((m) => m.id === this.euId) ? this.euId : (grupo.membros[0]?.id ?? ''));
    }

    this.pronto.set(true);
  }

  /** O nome de verdade (e não "Você"), para as iniciais do avatar. */
  protected nomeReal(id: string): string {
    return this.membros().find((m) => m.id === id)?.nome ?? '';
  }

  protected texto(evento: Event): string {
    return (evento.target as HTMLInputElement).value;
  }

  protected atualizar(id: string, mudanca: Partial<ParticipanteNoFormulario>): void {
    this.participantes.update((lista) => lista.map((p) => (p.id === id ? { ...p, ...mudanca } : p)));
  }

  /**
   * Troca a forma de divisão. Se os campos da nova forma estão vazios, começa pela divisão
   * igual, para a pessoa só ajustar o que for diferente.
   */
  protected mudarTipo(tipo: TipoDivisao): void {
    this.tipo.set(tipo);
    const incluidos = this.participantes().filter((p) => p.incluido);
    const ids = incluidos.map((p) => p.id);

    if (tipo === 'porValor' && incluidos.every((p) => p.valor.trim() === '') && this.totalCentavos()) {
      const partes = dividirIgual(this.totalCentavos()!, ids);
      this.participantes.update((lista) =>
        lista.map((p) => (partes.has(p.id) ? { ...p, valor: formatarNumero(partes.get(p.id)!) } : p)),
      );
    }

    if (tipo === 'porPorcentagem' && incluidos.every((p) => p.porcentagem.trim() === '')) {
      const pontos = dividirIgual(CEM_POR_CENTO, ids);
      this.participantes.update((lista) =>
        lista.map((p) => (pontos.has(p.id) ? { ...p, porcentagem: porcentagemParaCampo(pontos.get(p.id)!) } : p)),
      );
    }
  }

  /** Mensagem de erro do campo: primeiro a da API, depois a da validação local. */
  protected erro(campo: Campo): string | null {
    const daApi = this.errosDaApi()[campo];
    if (daApi) {
      return daApi;
    }
    if (!this.tentouSalvar()) {
      return null;
    }

    switch (campo) {
      case 'descricao': {
        const descricao = this.descricao().trim();
        if (!descricao) return 'Diga o que foi pago.';
        return descricao.length > 100 ? 'Use até 100 caracteres.' : null;
      }
      case 'valor': {
        const total = this.totalCentavos();
        if (total === null) return 'Use um valor como 12,50.';
        if (total === 0) return 'O valor precisa ser de pelo menos R$ 0,01.';
        return total > VALOR_MAXIMO_CENTAVOS ? 'O valor máximo é R$ 10.000.000,00.' : null;
      }
      case 'data':
        return this.data() ? null : 'Informe a data.';
      case 'pagoPorId':
        return this.pagoPorId() ? null : 'Escolha quem pagou.';
      case 'participantes':
        return this.divisao().pronta ? null : this.divisao().resumo;
    }
  }

  protected async salvar(): Promise<void> {
    this.tentouSalvar.set(true);
    this.errosDaApi.set({});
    this.erroGeral.set(null);

    const campos: Campo[] = ['descricao', 'valor', 'data', 'pagoPorId', 'participantes'];
    if (campos.some((campo) => this.erro(campo) !== null)) {
      this.erroGeral.set(
        this.erro('participantes') && campos.every((c) => c === 'participantes' || this.erro(c) === null)
          ? `Confira a divisão: ${this.divisao().resumo.charAt(0).toLowerCase()}${this.divisao().resumo.slice(1)}`
          : 'Confira os campos destacados antes de salvar.',
      );
      return;
    }

    const pedido: SalvarDespesaPedido = {
      descricao: this.descricao().trim(),
      valorCentavos: this.totalCentavos()!,
      pagoPorId: this.pagoPorId(),
      data: this.data(),
      tipoDivisao: this.tipo(),
      participantes: this.pedidoDosParticipantes(),
    };

    this.salvando.set(true);
    try {
      const url = `/api/grupos/${this.id()}/despesas`;
      await firstValueFrom(
        this.editando() ? this.http.put(`${url}/${this.despesaId()}`, pedido) : this.http.post(url, pedido),
      );
      await this.router.navigate(['/grupos', this.id()]);
    } catch (erro) {
      const erros = lerErros(erro, 'Não foi possível salvar a despesa.');
      const porCampo: Partial<Record<Campo, string>> = {};
      for (const [chave, mensagem] of Object.entries(erros.campos)) {
        porCampo[CAMPOS_DA_API[chave] ?? 'participantes'] = mensagem;
      }
      this.errosDaApi.set(porCampo);
      this.erroGeral.set(erros.geral);
    } finally {
      this.salvando.set(false);
    }
  }

  private pedidoDosParticipantes(): ParticipantePedido[] {
    const { partes, pontosBase } = this.divisao();
    return this.participantes()
      .filter((p) => p.incluido)
      .map((p) => {
        switch (this.tipo()) {
          case 'porValor':
            return { usuarioId: p.id, valorCentavos: partes.get(p.id)! };
          case 'porPorcentagem':
            // Pontos-base para porcentagem: 3333 vira 33.33 (o JSON leva o número exato).
            return { usuarioId: p.id, porcentagem: pontosBase.get(p.id)! / 100 };
          default:
            return { usuarioId: p.id };
        }
      });
  }

  protected async excluir(): Promise<void> {
    this.salvando.set(true);
    this.erroGeral.set(null);

    try {
      await firstValueFrom(this.http.delete(`/api/grupos/${this.id()}/despesas/${this.despesaId()}`));
      await this.router.navigate(['/grupos', this.id()]);
    } catch (erro) {
      this.erroGeral.set(lerErros(erro, 'Não foi possível excluir a despesa.').geral);
      this.confirmandoExclusao.set(false);
    } finally {
      this.salvando.set(false);
    }
  }
}
