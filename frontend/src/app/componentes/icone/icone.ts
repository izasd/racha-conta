import { Component, input } from '@angular/core';

/** Os poucos ícones do app, desenhados com traço (24 × 24), na cor do texto ao redor. */
export type NomeDoIcone = 'voltar' | 'mais' | 'convidar' | 'recibo' | 'pagamento' | 'certo' | 'grupo' | 'convite';

const DESENHOS: Record<NomeDoIcone, string[]> = {
  voltar: ['M15 18l-6-6 6-6'],
  mais: ['M12 5v14', 'M5 12h14'],
  convidar: ['M15 20v-1a5 5 0 0 0-5-5H7a5 5 0 0 0-5 5v1', 'M8.5 10a3.5 3.5 0 1 0 0-7 3.5 3.5 0 0 0 0 7z', 'M19 8v6', 'M16 11h6'],
  recibo: ['M6 3h12v18l-3-2-3 2-3-2-3 2z', 'M9 8h6', 'M9 12h6', 'M9 16h3'],
  pagamento: ['M4 8h14', 'M14 4l4 4-4 4', 'M20 16H6', 'M10 12l-4 4 4 4'],
  certo: ['M5 12.5l4.5 4.5L19 7.5'],
  grupo: ['M16 20v-1a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v1', 'M9 11a3.5 3.5 0 1 0 0-7 3.5 3.5 0 0 0 0 7z', 'M22 20v-1a4 4 0 0 0-3-3.9', 'M16 4.1a3.5 3.5 0 0 1 0 6.8'],
  convite: ['M10 14a5 5 0 0 0 7 0l3-3a5 5 0 0 0-7-7l-1 1', 'M14 10a5 5 0 0 0-7 0l-3 3a5 5 0 0 0 7 7l1-1'],
};

@Component({
  selector: 'app-icone',
  template: `
    <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false">
      @for (caminho of desenho(); track $index) {
        <path [attr.d]="caminho" />
      }
    </svg>
  `,
  styles: `
    :host {
      display: inline-flex;
      flex: none;
      width: 1.25em;
      height: 1.25em;
    }

    svg {
      width: 100%;
      height: 100%;
      fill: none;
      stroke: currentColor;
      stroke-width: 2;
      stroke-linecap: round;
      stroke-linejoin: round;
    }
  `,
})
export class Icone {
  readonly nome = input.required<NomeDoIcone>();

  protected desenho(): string[] {
    return DESENHOS[this.nome()];
  }
}
