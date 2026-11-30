import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Atividade, Despesa, Grupo, Sugestao } from '../../nucleo/api';
import { Sessao } from '../../nucleo/sessao';
import { PaginaDoGrupo } from './grupo';

const EU = '01a22e15-0000-7000-8000-00000000000a';
const BRUNO = '01a22e15-0000-7000-8000-00000000000b';
const CARLA = '01a22e15-0000-7000-8000-00000000000c';

const grupo: Grupo = {
  id: 'g1',
  nome: 'Viagem para Floripa',
  codigoConvite: 'T7HtbKtcwAKp',
  criadoPorId: EU,
  criadoEm: '2026-11-16T20:00:00Z',
  membros: [
    { id: EU, nome: 'Ana', entrouEm: '2026-11-16T20:00:00Z', saldoCentavos: -29152 },
    { id: BRUNO, nome: 'Bruno', entrouEm: '2026-11-16T20:07:00Z', saldoCentavos: 49152 },
    { id: CARLA, nome: 'Carla', entrouEm: '2026-11-16T20:14:00Z', saldoCentavos: -20000 },
  ],
};

const sugestoes: Sugestao[] = [
  { deId: EU, deNome: 'Ana', paraId: BRUNO, paraNome: 'Bruno', valorCentavos: 29152 },
  { deId: CARLA, deNome: 'Carla', paraId: BRUNO, paraNome: 'Bruno', valorCentavos: 20000 },
];

const despesas: Despesa[] = [
  {
    id: 'd1',
    descricao: 'Casa',
    valorCentavos: 90000,
    pagoPorId: BRUNO,
    tipoDivisao: 'igual',
    data: '2026-11-18',
    criadoEm: '2026-11-18T12:00:00Z',
    partes: [EU, BRUNO, CARLA].map((usuarioId) => ({ usuarioId, valorCentavos: 30000, porcentagem: null })),
  },
];

const atividades: Atividade[] = [
  {
    tipo: 'despesa',
    id: 'd1',
    data: '2026-11-18',
    criadoEm: '2026-11-18T12:00:00Z',
    valorCentavos: 90000,
    descricao: 'Casa',
    deId: BRUNO,
    deNome: 'Bruno',
    paraId: null,
    paraNome: null,
  },
];

const texto = (elemento: Element | null | undefined) =>
  elemento?.textContent?.replace(/\s+/g, ' ').replaceAll(' ', ' ').trim();

describe('PaginaDoGrupo', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<PaginaDoGrupo>;
  let pagina: HTMLElement;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [PaginaDoGrupo],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: Sessao, useValue: { usuario: () => ({ id: EU, nome: 'Ana', email: 'a@a.com', ehVisitante: false }) } },
      ],
    });

    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(PaginaDoGrupo);
    fixture.componentRef.setInput('id', 'g1');
    pagina = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  /** Responde as quatro consultas da página: os dados do grupo ou, com 404, o grupo não encontrado. */
  async function responder(grupoOuErro: Grupo | 404 = grupo): Promise<void> {
    const respostas: [string, object | 404][] = [
      ['/api/grupos/g1', grupoOuErro],
      ['/api/grupos/g1/sugestoes', sugestoes],
      ['/api/grupos/g1/despesas', despesas],
      ['/api/grupos/g1/atividades', atividades],
    ];

    for (const [url, corpo] of respostas) {
      const requisicao = await vi.waitFor(() => http.expectOne(url));
      if (grupoOuErro === 404) {
        requisicao.flush({ detail: 'Grupo não encontrado.' }, { status: 404, statusText: 'Not Found' });
      } else {
        requisicao.flush(corpo);
      }
    }

    await fixture.whenStable();
  }

  it('mostra o saldo de quem está vendo e as pessoas do grupo', async () => {
    await responder();

    expect(texto(pagina.querySelector('h1'))).toBe('Viagem para Floripa');
    expect(texto(pagina.querySelector('.pessoas'))).toBe('Você, Bruno e Carla');
    expect(texto(pagina.querySelector('.frase'))).toBe('Você deve R$ 291,52 no grupo.');
  });

  it('põe "Você" no começo da lista de pessoas, mesmo quando entrou depois', async () => {
    await responder({ ...grupo, membros: [grupo.membros[1], grupo.membros[0], grupo.membros[2]] });

    expect(texto(pagina.querySelector('.pessoas'))).toBe('Você, Bruno e Carla');
  });

  it('num grupo só com quem criou, chama para convidar a turma e não oferece pagamento', async () => {
    await responder({ ...grupo, membros: [{ ...grupo.membros[0], saldoCentavos: 0 }] });

    expect(texto(pagina.querySelector('.sozinho'))).toContain('Por enquanto só você está no grupo.');
    const acoes = [...pagina.querySelectorAll('.acoes a')].map(texto);
    expect(acoes).toEqual(['Lançar despesa']);
  });

  it('diz quando a pessoa está quite', async () => {
    await responder({ ...grupo, membros: grupo.membros.map((m) => ({ ...m, saldoCentavos: 0 })) });

    expect(texto(pagina.querySelector('.frase'))).toBe('Você está quite com o grupo.');
  });

  it('lista as sugestões com um atalho para registrar cada pagamento', async () => {
    await responder();

    const linhas = [...pagina.querySelectorAll('.acertos li')];
    expect(linhas.map((l) => texto(l.querySelector('.quem')))).toEqual(['Você paga para Bruno', 'Carla paga para Bruno']);

    const registrar = linhas[0].querySelector('a')!;
    expect(registrar.getAttribute('href')).toBe(`/grupos/g1/pagamentos/novo?de=${EU}&para=${BRUNO}&valor=29152`);
  });

  it('mostra o saldo de cada membro', async () => {
    await responder();

    expect([...pagina.querySelectorAll('.saldos li')].map(texto)).toEqual([
      'Você deve R$ 291,52',
      'Bruno recebe R$ 491,52',
      'Carla deve R$ 200,00',
    ]);
  });

  it('mostra o histórico com a parte de quem está vendo', async () => {
    await responder();

    expect(texto(pagina.querySelector('app-historico .item'))).toContain('sua parte: R$ 300,00');
  });

  it('copia o link de convite', async () => {
    const copiar = vi.fn().mockResolvedValue(undefined);
    Object.defineProperty(navigator, 'clipboard', { value: { writeText: copiar }, configurable: true });
    await responder();

    pagina.querySelector<HTMLButtonElement>('.convite button')!.click();

    await vi.waitFor(() => expect(texto(pagina.querySelector('.copiado'))).toContain('Link copiado'));
    expect(copiar).toHaveBeenCalledWith(`${window.location.origin}/convite/T7HtbKtcwAKp`);
  });

  it('mostra o link num campo quando o navegador não deixa copiar', async () => {
    Object.defineProperty(navigator, 'clipboard', {
      value: { writeText: vi.fn().mockRejectedValue(new Error('negado')) },
      configurable: true,
    });
    await responder();

    pagina.querySelector<HTMLButtonElement>('.convite button')!.click();

    await vi.waitFor(() =>
      expect(pagina.querySelector<HTMLInputElement>('#link-convite')?.value).toContain('/convite/T7HtbKtcwAKp'),
    );
  });

  it('explica quando o grupo não existe ou a pessoa não é membro', async () => {
    await responder(404);

    expect(texto(pagina.querySelector('h1'))).toBe('Grupo não encontrado');
  });
});
