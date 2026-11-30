import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { autenticacaoInterceptor } from './autenticacao-interceptor';
import { Sessao } from './sessao';

describe('autenticacaoInterceptor', () => {
  let http: HttpClient;
  let controle: HttpTestingController;

  beforeEach(() => {
    localStorage.setItem(
      'rachaconta.sessao',
      JSON.stringify({
        token: 'token-da-ana',
        expiraEm: new Date(Date.now() + 60_000).toISOString(),
        usuario: { id: '01a22e12-0000-7000-8000-000000000001', nome: 'Ana', email: 'ana@exemplo.com', ehVisitante: false },
      }),
    );

    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([autenticacaoInterceptor])),
        provideHttpClientTesting(),
      ],
    });

    http = TestBed.inject(HttpClient);
    controle = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    controle.verify();
    localStorage.clear();
  });

  it('envia o token nas chamadas à API', () => {
    http.get('/api/grupos').subscribe();

    expect(controle.expectOne('/api/grupos').request.headers.get('Authorization')).toBe('Bearer token-da-ana');
  });

  it('não envia o token para outros endereços', () => {
    http.get('https://exemplo.com/dados').subscribe();

    expect(controle.expectOne('https://exemplo.com/dados').request.headers.has('Authorization')).toBe(false);
  });

  it('quando a API recusa o token (401), encerra a sessão e volta para o login', () => {
    const navegar = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    http.get('/api/grupos').subscribe({ error: () => undefined });
    controle.expectOne('/api/grupos').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(TestBed.inject(Sessao).token()).toBeNull();
    expect(navegar).toHaveBeenCalledWith(['/entrar'], { queryParams: { sessao: 'expirada' } });
  });
});
