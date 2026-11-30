import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { somenteAnonimo, somenteAutenticado } from './guardas';
import { Sessao } from './sessao';

describe('guardas', () => {
  const sessao = { valida: vi.fn(), sair: vi.fn() };

  beforeEach(() => {
    sessao.valida.mockReset();
    sessao.sair.mockReset();

    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: Sessao, useValue: sessao }],
    });
  });

  /** Resultado da guarda ao abrir a URL: true ou o endereço para onde ela manda. */
  function abrir(guarda: typeof somenteAutenticado, url: string): unknown {
    const resultado = TestBed.runInInjectionContext(() =>
      guarda({} as ActivatedRouteSnapshot, { url } as RouterStateSnapshot),
    );
    return resultado instanceof UrlTree ? TestBed.inject(Router).serializeUrl(resultado) : resultado;
  }

  describe('somenteAutenticado', () => {
    it('deixa passar quem tem sessão válida', () => {
      sessao.valida.mockReturnValue(true);

      expect(abrir(somenteAutenticado, '/grupos')).toBe(true);
    });

    it('manda para o login sem ?voltar= quando o destino é a lista de grupos', () => {
      sessao.valida.mockReturnValue(false);

      expect(abrir(somenteAutenticado, '/grupos')).toBe('/entrar');
      expect(sessao.sair).toHaveBeenCalled();
    });

    it('guarda as outras páginas em ?voltar=, para voltar a elas depois do login', () => {
      sessao.valida.mockReturnValue(false);

      expect(abrir(somenteAutenticado, '/convite/T7HtbKtcwAKp')).toBe('/entrar?voltar=%2Fconvite%2FT7HtbKtcwAKp');
    });
  });

  describe('somenteAnonimo', () => {
    it('deixa abrir o login sem sessão', () => {
      sessao.valida.mockReturnValue(false);

      expect(abrir(somenteAnonimo, '/entrar')).toBe(true);
    });

    it('leva quem já entrou para os grupos', () => {
      sessao.valida.mockReturnValue(true);

      expect(abrir(somenteAnonimo, '/entrar')).toBe('/grupos');
    });
  });
});
