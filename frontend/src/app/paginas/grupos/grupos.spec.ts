import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import type { MockInstance } from 'vitest';
import { GrupoResumo } from '../../nucleo/api';
import { Sessao } from '../../nucleo/sessao';
import { Grupos } from './grupos';

const viagem: GrupoResumo = { id: 'g-viagem', nome: 'Viagem para Floripa', quantidadeDeMembros: 4, saldoCentavos: -29152 };
const casa: GrupoResumo = { id: 'g-casa', nome: 'Casa', quantidadeDeMembros: 2, saldoCentavos: 12000 };
const futebol: GrupoResumo = { id: 'g-futebol', nome: 'Futebol', quantidadeDeMembros: 1, saldoCentavos: 0 };

/**
 * O texto como um leitor de tela lê: sem o que está escondido (aria-hidden, como as iniciais
 * dos avatares) e com os espaços juntados (o \s também pega o espaço que não quebra a linha).
 */
function texto(elemento: Element | null | undefined): string | undefined {
  if (!elemento) {
    return undefined;
  }
  const copia = elemento.cloneNode(true) as Element;
  copia.querySelectorAll('[aria-hidden="true"]').forEach((escondido) => escondido.remove());
  return copia.textContent?.replace(/\s+/g, ' ').trim();
}

describe('Grupos', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<Grupos>;
  let pagina: HTMLElement;
  let navegar: MockInstance<Router['navigate']>;

  async function abrir(grupos: GrupoResumo[], ehVisitante = false): Promise<void> {
    TestBed.configureTestingModule({
      imports: [Grupos],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: Sessao, useValue: { usuario: () => ({ id: 'eu', nome: 'Ana', email: 'a@a.com', ehVisitante }) } },
      ],
    });

    http = TestBed.inject(HttpTestingController);
    navegar = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(Grupos);
    pagina = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();

    (await vi.waitFor(() => http.expectOne('/api/grupos'))).flush(grupos);
    await fixture.whenStable();
  }

  function botao(textoDoBotao: string): HTMLButtonElement | undefined {
    return [...pagina.querySelectorAll<HTMLButtonElement>('button')].find((b) => texto(b) === textoDoBotao);
  }

  async function abrirPainel(textoDoBotao: string): Promise<void> {
    botao(textoDoBotao)!.click();
    await fixture.whenStable();
  }

  async function preencher(seletor: string, valor: string): Promise<void> {
    const campo = pagina.querySelector<HTMLInputElement>(seletor)!;
    campo.value = valor;
    campo.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  const enviar = () => pagina.querySelector('form.painel')!.dispatchEvent(new Event('submit'));

  afterEach(() => http.verify());

  it('mostra quanto a pessoa deve e tem a receber no total, sem compensar um com o outro', async () => {
    await abrir([viagem, casa, futebol]);

    expect([...pagina.querySelectorAll('.total')].map(texto)).toEqual(['Você deve R$ 291,52', 'Te devem R$ 120,00']);
  });

  it('mostra o saldo da pessoa em cada grupo', async () => {
    await abrir([viagem, casa, futebol]);

    expect([...pagina.querySelectorAll('.grupo')].map(texto)).toEqual([
      'Viagem para Floripa 4 pessoas você deve R$ 291,52',
      'Casa 2 pessoas te devem R$ 120,00',
      'Futebol 1 pessoa quite',
    ]);
    expect(pagina.querySelector('.grupo')?.getAttribute('href')).toBe('/grupos/g-viagem');
  });

  it('mostra os totais zerados, sem cor, quando a pessoa está quite em tudo', async () => {
    await abrir([futebol]);

    expect([...pagina.querySelectorAll('.total')].map(texto)).toEqual(['Você deve R$ 0,00', 'Te devem R$ 0,00']);
    expect(pagina.querySelectorAll('.total .valor.quite')).toHaveLength(2);
  });

  it('convida a criar um grupo quando não há nenhum', async () => {
    await abrir([]);

    expect(pagina.querySelector('.totais')).toBeNull();
    expect(texto(pagina.querySelector('.vazio'))).toContain('Você ainda não está em nenhum grupo.');
  });

  it('cria um grupo pelo painel "Novo grupo" e abre a página dele', async () => {
    await abrir([]);
    expect(pagina.querySelector('#nome-grupo')).toBeNull();

    await abrirPainel('Novo grupo');
    await preencher('#nome-grupo', 'Casa da praia');
    enviar();

    const criar = await vi.waitFor(() => http.expectOne({ method: 'POST', url: '/api/grupos' }));
    expect(criar.request.body).toEqual({ nome: 'Casa da praia' });
    criar.flush({ id: 'g-novo', nome: 'Casa da praia', codigoConvite: 'abc', criadoPorId: 'eu', criadoEm: '', membros: [] });

    await vi.waitFor(() => expect(navegar).toHaveBeenCalledWith(['/grupos', 'g-novo']));
  });

  it('não cria um grupo sem nome', async () => {
    await abrir([]);
    await abrirPainel('Novo grupo');

    await preencher('#nome-grupo', '   ');
    enviar();

    await vi.waitFor(() => expect(texto(pagina.querySelector('#erro-nome-grupo'))).toBe('Dê um nome ao grupo.'));
  });

  it('abre o convite colado, seja o link inteiro ou só o código', async () => {
    await abrir([]);
    await abrirPainel('Entrar com convite');

    await preencher('#link-convite', 'https://rachaconta.app/convite/T7HtbKtcwAKp');
    enviar();

    await vi.waitFor(() => expect(navegar).toHaveBeenCalledWith(['/convite', 'T7HtbKtcwAKp']));
  });

  it('explica o que colar quando o convite não parece um convite', async () => {
    await abrir([]);
    await abrirPainel('Entrar com convite');

    await preencher('#link-convite', 'https://rachaconta.app/grupos');
    enviar();

    await vi.waitFor(() => expect(texto(pagina.querySelector('#erro-convite'))).toContain('Cole o link do convite'));
    expect(navegar).not.toHaveBeenCalled();
  });

  it('abre um painel por vez e fecha ao clicar de novo', async () => {
    await abrir([]);

    await abrirPainel('Novo grupo');
    await abrirPainel('Entrar com convite');
    expect(pagina.querySelector('#nome-grupo')).toBeNull();
    expect(pagina.querySelector('#link-convite')).not.toBeNull();

    await abrirPainel('Entrar com convite');
    expect(pagina.querySelector('.painel')).toBeNull();
  });

  it('não oferece convite ao visitante, que não pode entrar em outros grupos', async () => {
    await abrir([viagem], true);

    expect(botao('Entrar com convite')).toBeUndefined();
  });
});
