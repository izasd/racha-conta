import { Component } from '@angular/core';
import { Icone, NomeDoIcone } from '../icone/icone';

/** O que o app faz, ao lado do login e do cadastro: uma frase e os três passos do uso. */
@Component({
  selector: 'app-apresentacao',
  imports: [Icone],
  template: `
    <section class="apresentacao" aria-labelledby="titulo-apresentacao">
      <h2 id="titulo-apresentacao">Divida as despesas do grupo e veja quem paga quem.</h2>
      <p class="resumo">Para viagens, a casa dividida ou o rolê de fim de semana.</p>

      <ul class="vantagens">
        @for (vantagem of vantagens; track vantagem.titulo) {
          <li>
            <span class="icone"><app-icone [nome]="vantagem.icone" /></span>
            <span>
              <strong>{{ vantagem.titulo }}</strong>
              <span class="detalhe">{{ vantagem.detalhe }}</span>
            </span>
          </li>
        }
      </ul>
    </section>
  `,
  styles: `
    .apresentacao {
      display: grid;
      gap: 1rem;
      padding: 2rem;
      border-radius: var(--raio-grande);
      background: var(--verde-escuro);
      color: #fff;
    }

    h2 {
      max-width: 20ch;
      font-size: clamp(var(--t2), 4vw, var(--t3));
    }

    .resumo {
      color: #cfe6da;
    }

    .vantagens {
      display: grid;
      gap: 1.1rem;
      margin: 1rem 0 0;
      padding: 0;
      list-style: none;
    }

    li {
      display: flex;
      align-items: flex-start;
      gap: 0.9rem;
    }

    .icone {
      display: inline-grid;
      place-items: center;
      width: 2.5rem;
      height: 2.5rem;
      border-radius: var(--raio);
      background: rgb(255 255 255 / 0.12);
    }

    strong,
    .detalhe {
      display: block;
    }

    .detalhe {
      color: #cfe6da;
      font-size: var(--t-1);
    }
  `,
})
export class Apresentacao {
  protected readonly vantagens: { icone: NomeDoIcone; titulo: string; detalhe: string }[] = [
    { icone: 'recibo', titulo: 'Lance quem pagou o quê', detalhe: 'Divida igual, por valor ou por porcentagem.' },
    { icone: 'certo', titulo: 'Saiba quanto cada um deve', detalhe: 'Os saldos fecham ao centavo.' },
    { icone: 'pagamento', titulo: 'Acerte com poucos pagamentos', detalhe: 'O app mostra quem paga quem.' },
  ];
}
