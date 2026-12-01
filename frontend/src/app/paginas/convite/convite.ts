import { HttpClient } from '@angular/common/http';
import { Component, OnInit, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { Grupo } from '../../nucleo/api';
import { lerErros } from '../../nucleo/erros';

/**
 * Destino do link de convite: coloca quem abriu no grupo e leva para a página dele. Quem já é
 * membro só é levado ao grupo. Sem login, a guarda manda para o login e volta para cá.
 */
@Component({
  selector: 'app-convite',
  imports: [RouterLink],
  template: `
    @if (erro(); as mensagem) {
      <section class="convite cartao" aria-labelledby="titulo-convite">
        <h1 id="titulo-convite">Não deu para entrar no grupo</h1>
        <p role="alert">{{ mensagem }}</p>
        <a routerLink="/grupos">Ver seus grupos</a>
      </section>
    } @else {
      <p class="suave" role="status">Entrando no grupo...</p>
    }
  `,
  styles: `
    .convite {
      display: grid;
      gap: 1rem;
      max-width: 40rem;
      margin-inline: auto;
    }
  `,
})
export class Convite implements OnInit {
  /** Código do convite, vindo da rota (/convite/:codigo). */
  readonly codigo = input.required<string>();

  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  protected readonly erro = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    try {
      const grupo = await firstValueFrom(
        this.http.post<Grupo>(`/api/grupos/entrar/${encodeURIComponent(this.codigo())}`, null),
      );
      // replaceUrl: o botão "voltar" do navegador não passa de novo pelo convite.
      await this.router.navigate(['/grupos', grupo.id], { replaceUrl: true });
    } catch (erro) {
      const mensagemPadrao = 'Não foi possível entrar no grupo. Tente abrir o link de novo.';
      this.erro.set(lerErros(erro, mensagemPadrao).geral ?? mensagemPadrao);
    }
  }
}
