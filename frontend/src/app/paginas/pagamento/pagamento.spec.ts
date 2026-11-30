import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import type { MockInstance } from 'vitest';
import { Grupo } from '../../nucleo/api';
import { Sessao } from '../../nucleo/sessao';
import { FormularioDePagamento } from './pagamento';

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

describe('FormularioDePagamento', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<FormularioDePagamento>;
  let pagina: HTMLElement;
  let navegar: MockInstance<Router['navigate']>;

  async function abrir(parametros: Record<string, string> = {}): Promise<void> {
    TestBed.configureTestingModule({
      imports: [FormularioDePagamento],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: Sessao, useValue: { usuario: () => ({ id: EU, nome: 'Ana', email: 'a@a.com', ehVisitante: false }) } },
      ],
    });

    http = TestBed.inject(HttpTestingController);
    navegar = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(FormularioDePagamento);
    fixture.componentRef.setInput('id', 'g1');
    for (const [nome, valor] of Object.entries(parametros)) {
      fixture.componentRef.setInput(nome, valor);
    }
    pagina = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();

    (await vi.waitFor(() => http.expectOne('/api/grupos/g1'))).flush(grupo);
    await vi.waitFor(() => {
      if (!pagina.querySelector('form')) throw new Error('O formulário ainda não apareceu.');
    });
  }

  afterEach(() => http.verify());

  const frase = () => pagina.querySelector('.frase')?.textContent?.replaceAll(' ', ' ').trim();
  const enviar = () => pagina.querySelector('form')!.dispatchEvent(new Event('submit'));

  async function escolher(seletor: string, valor: string): Promise<void> {
    const campo = pagina.querySelector<HTMLSelectElement>(seletor)!;
    campo.value = valor;
    campo.dispatchEvent(new Event('change'));
    await fixture.whenStable();
  }

  it('chega preenchido pela sugestão e registra o pagamento', async () => {
    await abrir({ de: CARLA, para: EU, valor: '68006' });

    expect(pagina.querySelector<HTMLInputElement>('#valor')!.value).toBe('680,06');
    expect(frase()).toBe('Carla pagou R$ 680,06 para você.');

    enviar();
    const pedido = await vi.waitFor(() => http.expectOne({ method: 'POST', url: '/api/grupos/g1/pagamentos' }));
    expect(pedido.request.body).toEqual({
      deId: CARLA,
      paraId: EU,
      valorCentavos: 68006,
      data: expect.stringMatching(/^\d{4}-\d{2}-\d{2}$/),
    });
    pedido.flush({});

    await vi.waitFor(() => expect(navegar).toHaveBeenCalledWith(['/grupos', 'g1']));
  });

  it('sem sugestão, começa com quem está vendo pagando para a próxima pessoa', async () => {
    await abrir();

    expect(pagina.querySelector<HTMLSelectElement>('#de')!.value).toBe(EU);
    expect(pagina.querySelector<HTMLSelectElement>('#para')!.value).toBe(BRUNO);
    expect(frase()).toBe('');
  });

  it('não registra um pagamento para a mesma pessoa', async () => {
    await abrir({ valor: '1000' });

    await escolher('#para', EU);
    enviar();
    await fixture.whenStable();

    expect(pagina.querySelector('#erro-para')?.textContent).toContain('precisa ser outra pessoa');
    http.expectNone('/api/grupos/g1/pagamentos');
  });

  it('ignora no endereço quem não é do grupo', async () => {
    await abrir({ de: 'alguem-de-fora', para: 'outra-pessoa' });

    expect(pagina.querySelector<HTMLSelectElement>('#de')!.value).toBe(EU);
    expect(pagina.querySelector<HTMLSelectElement>('#para')!.value).toBe(BRUNO);
  });
});
