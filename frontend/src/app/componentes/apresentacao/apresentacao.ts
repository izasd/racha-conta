import { Component } from '@angular/core';
import { formatarReais } from '../../nucleo/dinheiro';

/**
 * O que o app faz, mostrado com uma conta de verdade: R$ 100,00 divididos por três não dão
 * R$ 33,33 para cada (faltaria um centavo), e os saldos viram dois pagamentos.
 */
@Component({
  selector: 'app-apresentacao',
  template: `
    <section class="apresentacao" aria-labelledby="titulo-apresentacao">
      <h2 id="titulo-apresentacao" class="tinta">Divida as despesas do grupo e veja quem paga quem.</h2>
      <p class="resumo">
        Cada um lança o que pagou. O RachaConta calcula os saldos e sugere o menor número de pagamentos
        para todo mundo ficar quite.
      </p>

      <figure class="folha">
        <figcaption class="visualmente-oculto">Exemplo: um jantar de R$ 100,00 pago pela Ana e dividido entre três pessoas.</figcaption>
        <p class="linha"><span>Jantar, pago pela Ana</span> <span class="tinta">{{ reais(10000) }}</span></p>
        @for (parte of partes; track parte.nome) {
          <p class="linha recuo"><span>{{ parte.nome }}</span> <span class="tinta">{{ reais(parte.valor) }}</span></p>
        }
        <p class="linha nota suave">O centavo que sobra vai para alguém.</p>
        <p class="linha"><span><span class="deve">Bruno</span> paga à <span class="recebe">Ana</span></span> <span class="tinta">{{ reais(3333) }}</span></p>
        <p class="linha"><span><span class="deve">Carla</span> paga à <span class="recebe">Ana</span></span> <span class="tinta">{{ reais(3333) }}</span></p>
      </figure>
    </section>
  `,
  styles: `
    .apresentacao {
      display: grid;
      gap: 1rem;
    }

    h2 {
      max-width: 22ch;
      color: var(--azul);
      font-size: clamp(var(--t3), 5vw, var(--t4));
    }

    .resumo {
      max-width: 46ch;
      color: var(--texto-suave);
      font-size: var(--t1);
    }

    /* Folha de caderno: a margem vermelha à esquerda e cada linha escrita sobre a pauta. */
    .folha {
      margin: 1rem 0 0;
      padding-left: 3.5rem;
      border-top: 1px solid var(--pauta);
      background-color: var(--superficie);
      background-image:
        linear-gradient(to right, transparent 2.5rem, var(--margem) 2.5rem, var(--margem) calc(2.5rem + 1.5px), transparent 0),
        linear-gradient(to bottom, transparent calc(var(--linha) - 1px), var(--pauta) 0);
      background-size: 100% 100%, 100% var(--linha);
    }

    .linha {
      display: flex;
      align-items: flex-end;
      justify-content: space-between;
      gap: 1rem;
      height: var(--linha);
      padding: 0 1rem 0.45rem 0;
    }

    .recuo {
      padding-left: 1.5rem;
    }

    .nota {
      font-size: var(--t-1);
    }
  `,
})
export class Apresentacao {
  protected readonly partes = [
    { nome: 'Ana', valor: 3334 },
    { nome: 'Bruno', valor: 3333 },
    { nome: 'Carla', valor: 3333 },
  ];

  protected readonly reais = formatarReais;
}
