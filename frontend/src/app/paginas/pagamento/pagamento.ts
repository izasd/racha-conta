import { HttpClient, httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { Icone } from '../../componentes/icone/icone';
import { Grupo, RegistrarPagamentoPedido } from '../../nucleo/api';
import { dataLocal } from '../../nucleo/datas';
import { VALOR_MAXIMO_CENTAVOS, formatarNumero, formatarReais, lerReais } from '../../nucleo/dinheiro';
import { lerErros } from '../../nucleo/erros';
import { Sessao } from '../../nucleo/sessao';

type Campo = 'deId' | 'paraId' | 'valor' | 'data';

// As chaves de erro da API (ValidadorDePagamento) e o campo do formulário de cada uma.
const CAMPOS_DA_API: Record<string, Campo> = { deId: 'deId', paraId: 'paraId', valorCentavos: 'valor', data: 'data' };

/**
 * Registra um pagamento entre duas pessoas do grupo. Vindo de uma sugestão, chega preenchido
 * (?de=...&para=...&valor=...), e a pessoa só confirma ou muda o valor se pagou uma parte.
 */
@Component({
  selector: 'app-pagamento',
  imports: [RouterLink, Icone],
  templateUrl: './pagamento.html',
  styleUrl: './pagamento.css',
})
export class FormularioDePagamento {
  /** Id do grupo (/grupos/:id/pagamentos/novo). */
  readonly id = input.required<string>();
  // Vêm da sugestão, pelo endereço.
  readonly de = input<string>();
  readonly para = input<string>();
  readonly valor = input<string>();

  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly euId = inject(Sessao).usuario()?.id ?? '';

  protected readonly grupo = httpResource<Grupo>(() => `/api/grupos/${this.id()}`);
  protected readonly membros = computed(() => (this.grupo.hasValue() ? this.grupo.value().membros : []));
  protected readonly nomes = computed(
    () => new Map(this.membros().map((m) => [m.id, m.id === this.euId ? 'Você' : m.nome])),
  );

  protected readonly deId = signal('');
  protected readonly paraId = signal('');
  protected readonly valorTexto = signal('');
  protected readonly data = signal(dataLocal(new Date()));
  protected readonly pronto = signal(false);
  protected readonly veioDeSugestao = signal(false);

  protected readonly valorCentavos = computed(() => lerReais(this.valorTexto()));

  /** "Carla pagou R$ 680,06 para Bruno.", para conferir antes de registrar. */
  protected readonly frase = computed(() => {
    const valor = this.valorCentavos();
    if (!this.deId() || !this.paraId() || this.deId() === this.paraId() || !valor) {
      return null;
    }
    const para = this.paraId() === this.euId ? 'você' : this.nomes().get(this.paraId());
    return `${this.nomes().get(this.deId())} pagou ${formatarReais(valor)} para ${para}.`;
  });

  protected readonly tentouSalvar = signal(false);
  private readonly errosDaApi = signal<Partial<Record<Campo, string>>>({});
  protected readonly erroGeral = signal<string | null>(null);
  protected readonly salvando = signal(false);

  constructor() {
    effect(() => {
      if (this.pronto() || !this.grupo.hasValue()) {
        return;
      }
      const membros = this.grupo.value().membros;
      untracked(() => this.preencher(membros.map((m) => m.id)));
    });
  }

  private preencher(ids: string[]): void {
    const membro = (id: string | undefined) => (id && ids.includes(id) ? id : undefined);
    const de = membro(this.de()) ?? membro(this.euId) ?? ids[0] ?? '';
    const para = membro(this.para()) ?? ids.find((id) => id !== de) ?? '';
    const valor = Number(this.valor());

    this.deId.set(de);
    this.paraId.set(para);
    if (Number.isSafeInteger(valor) && valor > 0) {
      this.valorTexto.set(formatarNumero(valor));
      this.veioDeSugestao.set(true);
    }
    this.pronto.set(true);
  }

  protected texto(evento: Event): string {
    return (evento.target as HTMLInputElement).value;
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
      case 'deId':
        return this.deId() ? null : 'Escolha quem pagou.';
      case 'paraId':
        if (!this.paraId()) return 'Escolha quem recebeu.';
        return this.paraId() === this.deId() ? 'Quem recebe precisa ser outra pessoa, e não quem pagou.' : null;
      case 'valor': {
        const valor = this.valorCentavos();
        if (valor === null) return 'Use um valor como 12,50.';
        if (valor === 0) return 'O valor precisa ser de pelo menos R$ 0,01.';
        return valor > VALOR_MAXIMO_CENTAVOS ? 'O valor máximo é R$ 10.000.000,00.' : null;
      }
      case 'data':
        return this.data() ? null : 'Informe a data.';
    }
  }

  protected async registrar(): Promise<void> {
    this.tentouSalvar.set(true);
    this.errosDaApi.set({});
    this.erroGeral.set(null);

    const campos: Campo[] = ['deId', 'paraId', 'valor', 'data'];
    if (campos.some((campo) => this.erro(campo) !== null)) {
      return;
    }

    const pedido: RegistrarPagamentoPedido = {
      deId: this.deId(),
      paraId: this.paraId(),
      valorCentavos: this.valorCentavos()!,
      data: this.data(),
    };

    this.salvando.set(true);
    try {
      await firstValueFrom(this.http.post(`/api/grupos/${this.id()}/pagamentos`, pedido));
      await this.router.navigate(['/grupos', this.id()]);
    } catch (erro) {
      const erros = lerErros(erro, 'Não foi possível registrar o pagamento.');
      const porCampo: Partial<Record<Campo, string>> = {};
      for (const [chave, mensagem] of Object.entries(erros.campos)) {
        const campo = CAMPOS_DA_API[chave];
        if (campo) {
          porCampo[campo] = mensagem;
        } else {
          this.erroGeral.set(mensagem);
        }
      }
      this.errosDaApi.set(porCampo);
      if (erros.geral) {
        this.erroGeral.set(erros.geral);
      }
    } finally {
      this.salvando.set(false);
    }
  }
}
