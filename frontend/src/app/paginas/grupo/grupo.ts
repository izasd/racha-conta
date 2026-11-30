import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { Historico } from '../../componentes/historico/historico';
import { Atividade, Despesa, Grupo, Sugestao } from '../../nucleo/api';
import { formatarReais } from '../../nucleo/dinheiro';
import { montarHistorico } from '../../nucleo/historico';
import { situacaoDoSaldo } from '../../nucleo/saldo';
import { Sessao } from '../../nucleo/sessao';
import { linkDoConvite } from '../../nucleo/url';

const LISTA = new Intl.ListFormat('pt-BR', { style: 'long', type: 'conjunction' });

@Component({
  selector: 'app-pagina-do-grupo',
  imports: [RouterLink, Historico],
  templateUrl: './grupo.html',
  styleUrl: './grupo.css',
})
export class PaginaDoGrupo {
  /** Id do grupo, vindo da rota (/grupos/:id). */
  readonly id = input.required<string>();

  protected readonly euId = inject(Sessao).usuario()?.id ?? '';

  protected readonly grupo = httpResource<Grupo>(() => `/api/grupos/${this.id()}`);
  protected readonly sugestoes = httpResource<Sugestao[]>(() => `/api/grupos/${this.id()}/sugestoes`, { defaultValue: [] });
  private readonly despesas = httpResource<Despesa[]>(() => `/api/grupos/${this.id()}/despesas`, { defaultValue: [] });
  private readonly atividades = httpResource<Atividade[]>(() => `/api/grupos/${this.id()}/atividades`, {
    defaultValue: [],
  });

  // Um recurso com erro lança exceção ao ler value(): por isso o hasValue() antes.
  private readonly membros = computed(() => (this.grupo.hasValue() ? this.grupo.value().membros : []));

  protected readonly historico = computed(() =>
    this.atividades.hasValue() && this.despesas.hasValue()
      ? montarHistorico(this.atividades.value(), this.despesas.value(), this.euId)
      : [],
  );

  protected readonly meuSaldo = computed(() => this.membros().find((m) => m.id === this.euId)?.saldoCentavos ?? 0);

  /** "Você, Bruno, Carla e Diego": quem está vendo vem primeiro, depois os outros na ordem em que entraram. */
  protected readonly pessoas = computed(() => {
    const outros = this.membros().filter((m) => m.id !== this.euId).map((m) => m.nome);
    return LISTA.format(this.membros().length > outros.length ? ['Você', ...outros] : outros);
  });

  /** Quem não é membro recebe o mesmo 404 de um grupo que não existe. */
  protected readonly naoEncontrado = computed(() => {
    const erro = this.grupo.error();
    return erro instanceof HttpErrorResponse && erro.status === 404;
  });

  protected readonly erroAoCarregar = computed(
    () => !this.naoEncontrado() && [this.grupo, this.sugestoes, this.despesas, this.atividades].some((r) => r.error()),
  );

  protected readonly copiado = signal(false);
  /** Quando o navegador não deixa copiar, o link aparece num campo para copiar à mão. */
  protected readonly linkParaCopiar = signal<string | null>(null);

  protected readonly reais = formatarReais;
  protected readonly situacao = situacaoDoSaldo;

  constructor() {
    const titulo = inject(Title);
    effect(() => {
      if (this.grupo.hasValue()) {
        titulo.setTitle(`${this.grupo.value().nome} | RachaConta`);
      }
    });
  }

  protected nome(id: string, nome: string, maiuscula = true): string {
    if (id !== this.euId) {
      return nome;
    }
    return maiuscula ? 'Você' : 'você';
  }

  protected recarregar(): void {
    for (const recurso of [this.grupo, this.sugestoes, this.despesas, this.atividades]) {
      recurso.reload();
    }
  }

  protected async copiarConvite(codigo: string): Promise<void> {
    const link = linkDoConvite(codigo);
    this.copiado.set(false);

    try {
      await navigator.clipboard.writeText(link);
      this.copiado.set(true);
      this.linkParaCopiar.set(null);
    } catch {
      this.linkParaCopiar.set(link);
    }
  }
}
