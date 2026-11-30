import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import type { MockInstance } from 'vitest';
import { GrupoResumo } from '../../nucleo/api';
import { Sessao } from '../../nucleo/sessao';
import { Grupos } from './grupos';

const viagem: GrupoResumo = { id: 'g-viagem', nome: 'Viagem para Floripa', quantidadeDeMembros: 4, saldoCentavos: -29152 };
const casa: GrupoResumo = { id: 'g-casa', nome: 'Casa', quantidadeDeMembros: 2, saldoCentavos: 12000 };
const futebol: GrupoResumo = { id: 'g-futebol', nome: 'Futebol', quantidadeDeMembros: 1, saldoCentavos: 0 };

/** Texto sem as quebras de linha e com espaço comum no lugar do que não quebra a linha. */
const texto = (elemento: Element | null) => elemento?.textContent?.replace(/\s+/g, ' ').trim();

describe('Grupos', () => {
  let http: HttpTestingController;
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
    const fixture = TestBed.createComponent(Grupos);
    pagina = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();

    (await vi.waitFor(() => http.expectOne('/api/grupos'))).flush(grupos);
    await fixture.whenStable();
  }

  function preencher(seletor: string, valor: string): void {
    const campo = pagina.querySelector<HTMLInputElement>(seletor)!;
    campo.value = valor;
    campo.dispatchEvent(new Event('input'));
  }

  afterEach(() => http.verify());

  it('mostra quanto a pessoa deve e tem a receber no total, sem compensar um com o outro', async () => {
    await abrir([viagem, casa, futebol]);

    expect(texto(pagina.querySelector('.total'))).toBe('No total, você deve R$ 291,52 e te devem R$ 120,00.');
  });

  it('mostra o saldo da pessoa em cada grupo', async () => {
    await abrir([viagem, casa, futebol]);

    const linhas = [...pagina.querySelectorAll('.grupo')].map(texto);
    expect(linhas).toEqual([
      'Viagem para Floripa 4 pessoas você deve R$ 291,52',
      'Casa 2 pessoas te devem R$ 120,00',
      'Futebol 1 pessoa você está quite',
    ]);
    expect(pagina.querySelector('.grupo')?.getAttribute('href')).toBe('/grupos/g-viagem');
  });

  it('diz quando a pessoa está quite em tudo', async () => {
    await abrir([futebol]);

    expect(texto(pagina.querySelector('.total'))).toBe('Você está quite em todos os grupos.');
  });

  it('convida a criar um grupo quando não há nenhum', async () => {
    await abrir([]);

    expect(pagina.querySelector('.total')).toBeNull();
    expect(texto(pagina.querySelector('.vazio'))).toContain('Você ainda não está em nenhum grupo.');
  });

  it('cria um grupo e abre a página dele', async () => {
    await abrir([]);

    preencher('#nome-grupo', 'Casa da praia');
    pagina.querySelector('form')!.dispatchEvent(new Event('submit'));

    const criar = await vi.waitFor(() => http.expectOne({ method: 'POST', url: '/api/grupos' }));
    expect(criar.request.body).toEqual({ nome: 'Casa da praia' });
    criar.flush({ id: 'g-novo', nome: 'Casa da praia', codigoConvite: 'abc', criadoPorId: 'eu', criadoEm: '', membros: [] });

    await vi.waitFor(() => expect(navegar).toHaveBeenCalledWith(['/grupos', 'g-novo']));
  });

  it('não cria um grupo sem nome', async () => {
    await abrir([]);

    preencher('#nome-grupo', '   ');
    pagina.querySelector('form')!.dispatchEvent(new Event('submit'));

    await vi.waitFor(() => expect(texto(pagina.querySelector('#erro-nome-grupo'))).toBe('Dê um nome ao grupo.'));
  });

  it('abre o convite colado, seja o link inteiro ou só o código', async () => {
    await abrir([]);

    preencher('#link-convite', 'https://rachaconta.app/convite/T7HtbKtcwAKp');
    pagina.querySelectorAll('form')[1].dispatchEvent(new Event('submit'));

    await vi.waitFor(() => expect(navegar).toHaveBeenCalledWith(['/convite', 'T7HtbKtcwAKp']));
  });

  it('explica o que colar quando o convite não parece um convite', async () => {
    await abrir([]);

    preencher('#link-convite', 'https://rachaconta.app/grupos');
    pagina.querySelectorAll('form')[1].dispatchEvent(new Event('submit'));

    await vi.waitFor(() => expect(texto(pagina.querySelector('#erro-convite'))).toContain('Cole o link do convite'));
    expect(navegar).not.toHaveBeenCalled();
  });

  it('não oferece convite ao visitante, que não pode entrar em outros grupos', async () => {
    await abrir([viagem], true);

    expect(pagina.querySelector('#link-convite')).toBeNull();
  });
});
