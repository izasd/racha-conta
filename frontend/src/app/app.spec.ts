import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { LoginResposta } from './nucleo/api';

function salvarSessao(ehVisitante: boolean): void {
  const resposta: LoginResposta = {
    token: 'token-de-teste',
    expiraEm: new Date(Date.now() + 60_000).toISOString(),
    usuario: { id: '01a22e12-0000-7000-8000-000000000001', nome: 'Ana Souza', email: 'ana@exemplo.com', ehVisitante },
  };
  localStorage.setItem('rachaconta.sessao', JSON.stringify(resposta));
}

describe('App', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({ imports: [App], providers: [provideRouter([])] });
  });

  function abrir(): HTMLElement {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('mostra a marca e nenhuma conta para quem não entrou', () => {
    const pagina = abrir();

    expect(pagina.querySelector('.marca')?.getAttribute('aria-label')).toBe('RachaConta, início');
    expect(pagina.querySelector('.conta')).toBeNull();
  });

  it('mostra o nome de quem entrou, sem o aviso de visitante', () => {
    salvarSessao(false);
    const pagina = abrir();

    expect(pagina.querySelector('.conta-nome')?.textContent).toBe('Ana Souza');
    expect(pagina.querySelector('.aviso-visitante')).toBeNull();
  });

  it('avisa o visitante que a conta é temporária', () => {
    salvarSessao(true);

    expect(abrir().querySelector('.aviso-visitante')?.textContent).toContain('somem em 24 horas');
  });
});
