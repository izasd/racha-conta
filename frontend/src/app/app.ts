import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { corDoAvatar, iniciais } from './nucleo/avatar';
import { Sessao } from './nucleo/sessao';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  protected readonly sessao = inject(Sessao);
  private readonly router = inject(Router);

  protected readonly iniciais = iniciais;
  protected readonly cor = corDoAvatar;

  protected sair(): void {
    this.sessao.sair();
    void this.router.navigate(['/entrar']);
  }

  /** O visitante sai da conta temporária e vai para o cadastro. */
  protected criarConta(): void {
    this.sessao.sair();
    void this.router.navigate(['/cadastro']);
  }
}
