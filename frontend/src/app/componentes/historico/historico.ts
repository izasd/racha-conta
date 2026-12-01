import { formatDate } from '@angular/common';
import { Component, LOCALE_ID, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { dataLocal } from '../../nucleo/datas';
import { formatarReais } from '../../nucleo/dinheiro';
import { ItemDoHistorico } from '../../nucleo/historico';
import { Icone } from '../icone/icone';

interface DiaDoExtrato {
  data: string;
  titulo: string;
  itens: ItemDoHistorico[];
}

/**
 * Despesas e pagamentos do grupo como um extrato de banco: agrupados por dia, do mais recente
 * para o mais antigo, com o valor à direita. Cada despesa abre para edição.
 */
@Component({
  selector: 'app-historico',
  imports: [RouterLink, Icone],
  templateUrl: './historico.html',
  styleUrl: './historico.css',
})
export class Historico {
  readonly itens = input.required<ItemDoHistorico[]>();
  readonly grupoId = input.required<string>();

  private readonly idioma = inject(LOCALE_ID);

  /** Os itens já vêm em ordem de data; aqui só são juntados por dia. */
  protected readonly dias = computed(() => {
    const dias: DiaDoExtrato[] = [];
    for (const item of this.itens()) {
      const ultimo = dias.at(-1);
      if (ultimo?.data === item.data) {
        ultimo.itens.push(item);
      } else {
        dias.push({ data: item.data, titulo: this.tituloDoDia(item.data), itens: [item] });
      }
    }
    return dias;
  });

  protected readonly reais = formatarReais;

  private tituloDoDia(data: string): string {
    const hoje = new Date();
    const ontem = new Date(hoje.getFullYear(), hoje.getMonth(), hoje.getDate() - 1);
    if (data === dataLocal(hoje)) return 'Hoje';
    if (data === dataLocal(ontem)) return 'Ontem';

    const mesmoAno = data.startsWith(String(hoje.getFullYear()));
    return formatDate(data, mesmoAno ? "d 'de' MMMM" : "d 'de' MMMM 'de' y", this.idioma);
  }
}
