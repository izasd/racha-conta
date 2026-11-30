import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import type { MockInstance } from 'vitest';
import { Despesa, Grupo } from '../../nucleo/api';
import { Sessao } from '../../nucleo/sessao';
import { FormularioDeDespesa } from './despesa';

const EU = '01a22e15-0000-7000-8000-00000000000a';
const BRUNO = '01a22e15-0000-7000-8000-00000000000b';
const CARLA = '01a22e15-0000-7000-8000-00000000000c';

const grupo: Grupo = {
  id: 'g1',
  nome: 'Viagem para Floripa',
  codigoConvite: 'abc',
  criadoPorId: EU,
  criadoEm: '',
  membros: [EU, BRUNO, CARLA].map((id, i) => ({ id, nome: ['Ana', 'Bruno', 'Carla'][i], entrouEm: '', saldoCentavos: 0 })),
};

const gasolina: Despesa = {
  id: 'd1',
  descricao: 'Gasolina',
  valorCentavos: 31800,
  pagoPorId: CARLA,
  tipoDivisao: 'porPorcentagem',
  data: '2026-11-18',
  criadoEm: '',
  partes: [
    { usuarioId: EU, valorCentavos: 6360, porcentagem: 20 },
    { usuarioId: CARLA, valorCentavos: 25440, porcentagem: 80 },
  ],
};

describe('FormularioDeDespesa', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<FormularioDeDespesa>;
  let pagina: HTMLElement;
  let navegar: MockInstance<Router['navigate']>;

  async function abrir(despesa?: Despesa): Promise<void> {
    TestBed.configureTestingModule({
      imports: [FormularioDeDespesa],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: Sessao, useValue: { usuario: () => ({ id: EU, nome: 'Ana', email: 'a@a.com', ehVisitante: false }) } },
      ],
    });

    http = TestBed.inject(HttpTestingController);
    navegar = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(FormularioDeDespesa);
    fixture.componentRef.setInput('id', 'g1');
    if (despesa) {
      fixture.componentRef.setInput('despesaId', despesa.id);
    }
    pagina = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();

    (await vi.waitFor(() => http.expectOne('/api/grupos/g1'))).flush(grupo);
    if (despesa) {
      (await vi.waitFor(() => http.expectOne(`/api/grupos/g1/despesas/${despesa.id}`))).flush(despesa);
    }
    await vi.waitFor(() => {
      if (!pagina.querySelector('form')) throw new Error('O formulário ainda não apareceu.');
    });
  }

  afterEach(() => http.verify());

  async function preencher(seletor: string | HTMLInputElement, valor: string): Promise<void> {
    const campo = typeof seletor === 'string' ? pagina.querySelector<HTMLInputElement>(seletor)! : seletor;
    campo.value = valor;
    campo.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  async function clicar(elemento: HTMLElement): Promise<void> {
    elemento.click();
    await fixture.whenStable();
  }

  const camposDasPartes = () => [...pagina.querySelectorAll<HTMLInputElement>('.participantes input[type=text]')];
  const resumo = () => pagina.querySelector('.resumo')?.textContent?.replaceAll(' ', ' ').trim();
  const enviar = () => pagina.querySelector('form')!.dispatchEvent(new Event('submit'));

  it('lança uma despesa dividida igualmente, com quem está vendo como pagador', async () => {
    await abrir();

    await preencher('#descricao', ' Mercado ');
    await preencher('#valor', '100');
    expect(resumo()).toBe('Dividido igualmente entre 3 pessoas.');
    expect([...pagina.querySelectorAll('.previa')].map((p) => p.textContent?.replaceAll(' ', ' ').trim())).toEqual([
      'R$ 33,34',
      'R$ 33,33',
      'R$ 33,33',
    ]);

    enviar();
    const pedido = await vi.waitFor(() => http.expectOne({ method: 'POST', url: '/api/grupos/g1/despesas' }));
    expect(pedido.request.body).toEqual({
      descricao: 'Mercado',
      valorCentavos: 10000,
      pagoPorId: EU,
      data: expect.stringMatching(/^\d{4}-\d{2}-\d{2}$/),
      tipoDivisao: 'igual',
      participantes: [{ usuarioId: EU }, { usuarioId: BRUNO }, { usuarioId: CARLA }],
    });
    pedido.flush({});

    await vi.waitFor(() => expect(navegar).toHaveBeenCalledWith(['/grupos', 'g1']));
  });

  it('por valor, começa pela divisão igual e não envia enquanto a soma não fecha', async () => {
    await abrir();
    await preencher('#descricao', 'Jantar');
    await preencher('#valor', '90');

    await clicar(pagina.querySelectorAll<HTMLInputElement>('input[name=tipo]')[1]);
    expect(camposDasPartes().map((c) => c.value)).toEqual(['30,00', '30,00', '30,00']);

    await preencher(camposDasPartes()[0], '40');
    expect(resumo()).toBe('Passou R$ 10,00 de R$ 90,00.');

    enviar();
    await fixture.whenStable();
    expect(pagina.querySelector('.aviso-erro')?.textContent?.replaceAll(' ', ' ')).toContain(
      'Confira a divisão: passou R$ 10,00 de R$ 90,00.',
    );
    http.expectNone('/api/grupos/g1/despesas');

    await preencher(camposDasPartes()[1], '20');
    expect(resumo()).toBe('Fechou R$ 90,00.');

    enviar();
    const pedido = await vi.waitFor(() => http.expectOne({ method: 'POST', url: '/api/grupos/g1/despesas' }));
    expect(pedido.request.body.participantes).toEqual([
      { usuarioId: EU, valorCentavos: 4000 },
      { usuarioId: BRUNO, valorCentavos: 2000 },
      { usuarioId: CARLA, valorCentavos: 3000 },
    ]);
    pedido.flush({});
  });

  it('edita uma despesa por porcentagem com os números que foram digitados', async () => {
    await abrir(gasolina);

    expect(pagina.querySelector('h1')?.textContent).toBe('Editar despesa');
    expect(pagina.querySelector<HTMLInputElement>('#valor')!.value).toBe('318,00');
    // O Bruno não participou: fica desmarcado e sem porcentagem.
    expect(camposDasPartes().map((c) => [c.value, c.disabled])).toEqual([
      ['20', false],
      ['', true],
      ['80', false],
    ]);

    await preencher(camposDasPartes()[0], '25,5');
    await preencher(camposDasPartes()[2], '74,5');
    expect(resumo()).toBe('Fechou 100%.');

    enviar();
    const pedido = await vi.waitFor(() => http.expectOne({ method: 'PUT', url: '/api/grupos/g1/despesas/d1' }));
    expect(pedido.request.body.participantes).toEqual([
      { usuarioId: EU, porcentagem: 25.5 },
      { usuarioId: CARLA, porcentagem: 74.5 },
    ]);
    pedido.flush({});
    await vi.waitFor(() => expect(navegar).toHaveBeenCalledWith(['/grupos', 'g1']));
  });

  it('exclui a despesa só depois de confirmar', async () => {
    await abrir(gasolina);

    await clicar([...pagina.querySelectorAll<HTMLButtonElement>('.exclusao button')].find((b) => b.textContent?.includes('Excluir despesa'))!);
    http.expectNone({ method: 'DELETE' });

    await clicar([...pagina.querySelectorAll<HTMLButtonElement>('.exclusao button')].find((b) => b.textContent?.trim() === 'Excluir')!);
    (await vi.waitFor(() => http.expectOne({ method: 'DELETE', url: '/api/grupos/g1/despesas/d1' }))).flush(null, {
      status: 204,
      statusText: 'No Content',
    });

    await vi.waitFor(() => expect(navegar).toHaveBeenCalledWith(['/grupos', 'g1']));
  });

  it('mostra no campo o erro que a API devolver', async () => {
    await abrir();
    await preencher('#descricao', 'Mercado');
    await preencher('#valor', '100');

    enviar();
    (await vi.waitFor(() => http.expectOne('/api/grupos/g1/despesas'))).flush(
      { errors: { descricao: ['Informe uma descrição com até 100 caracteres.'] } },
      { status: 400, statusText: 'Bad Request' },
    );

    await vi.waitFor(() =>
      expect(pagina.querySelector('#erro-descricao')?.textContent).toContain('Informe uma descrição com até 100 caracteres.'),
    );
    expect(navegar).not.toHaveBeenCalled();
  });
});
