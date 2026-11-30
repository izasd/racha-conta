import { DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatarReais } from '../../nucleo/dinheiro';
import { ItemDoHistorico } from '../../nucleo/historico';

/**
 * Despesas e pagamentos do grupo como num caderno de contas: o dia fica à esquerda da linha
 * de margem, escrito uma vez só, e cada despesa abre para edição.
 */
@Component({
  selector: 'app-historico',
  imports: [DatePipe, RouterLink],
  templateUrl: './historico.html',
  styleUrl: './historico.css',
})
export class Historico {
  readonly itens = input.required<ItemDoHistorico[]>();
  readonly grupoId = input.required<string>();

  protected readonly reais = formatarReais;
}
