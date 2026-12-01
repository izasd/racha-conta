import { HttpClient, httpResource } from '@angular/common/http';
import { Component, Injector, afterNextRender, computed, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { Icone } from '../../componentes/icone/icone';
import { Grupo, GrupoResumo } from '../../nucleo/api';
import { corDoAvatar, iniciais } from '../../nucleo/avatar';
import { formatarReais } from '../../nucleo/dinheiro';
import { lerErros } from '../../nucleo/erros';
import { situacaoDoSaldo, somarSaldos } from '../../nucleo/saldo';
import { Sessao } from '../../nucleo/sessao';
import { codigoDoConvite } from '../../nucleo/url';

/** Os dois painéis que abrem no topo da página; só um por vez. */
type Painel = 'novo' | 'convite';

@Component({
  selector: 'app-grupos',
  imports: [ReactiveFormsModule, RouterLink, Icone],
  templateUrl: './grupos.html',
  styleUrl: './grupos.css',
})
export class Grupos {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  private readonly campos = inject(NonNullableFormBuilder);

  protected readonly ehVisitante = inject(Sessao).usuario()?.ehVisitante ?? false;

  protected readonly grupos = httpResource<GrupoResumo[]>(() => '/api/grupos', { defaultValue: [] });
  protected readonly totais = computed(() =>
    somarSaldos(this.grupos.hasValue() ? this.grupos.value().map((g) => g.saldoCentavos) : []),
  );

  // Mesma regra da API (Group.TamanhoMaximoNome).
  protected readonly novoGrupo = this.campos.group({
    nome: ['', [Validators.required, Validators.maxLength(100), Validators.pattern(/\S/)]],
  });
  protected readonly convite = this.campos.group({ link: ['', Validators.required] });

  protected readonly painel = signal<Painel | null>(null);
  protected readonly criando = signal(false);
  protected readonly erroAoCriar = signal<string | null>(null);
  protected readonly erroDoConvite = signal<string | null>(null);

  protected readonly reais = formatarReais;
  protected readonly situacao = situacaoDoSaldo;
  protected readonly iniciais = iniciais;
  protected readonly cor = corDoAvatar;

  /** Abre (ou fecha, se já estiver aberto) um painel e põe o cursor no campo dele. */
  protected alternar(painel: Painel): void {
    this.painel.update((atual) => (atual === painel ? null : painel));
    if (this.painel()) {
      afterNextRender(() => document.querySelector<HTMLInputElement>('.painel input')?.focus(), {
        injector: this.injector,
      });
    }
  }

  protected async criarGrupo(): Promise<void> {
    if (this.novoGrupo.invalid) {
      this.novoGrupo.markAllAsTouched();
      return;
    }

    this.criando.set(true);
    this.erroAoCriar.set(null);

    try {
      const grupo = await firstValueFrom(this.http.post<Grupo>('/api/grupos', this.novoGrupo.getRawValue()));
      await this.router.navigate(['/grupos', grupo.id]);
    } catch (erro) {
      const erros = lerErros(erro, 'Não foi possível criar o grupo.');
      this.erroAoCriar.set(erros.campos['nome'] ?? erros.geral);
    } finally {
      this.criando.set(false);
    }
  }

  /** A página do convite (/convite/:codigo) é quem coloca a pessoa no grupo. */
  protected async abrirConvite(): Promise<void> {
    const codigo = codigoDoConvite(this.convite.getRawValue().link);
    if (!codigo) {
      this.erroDoConvite.set('Cole o link do convite ou só o código que vem no fim dele.');
      return;
    }

    this.erroDoConvite.set(null);
    await this.router.navigate(['/convite', codigo]);
  }

  protected nomeInvalido(): boolean {
    const nome = this.novoGrupo.controls.nome;
    return nome.invalid && nome.touched;
  }
}
