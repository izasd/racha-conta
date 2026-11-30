import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import type { MockInstance } from 'vitest';
import { Sessao } from '../../nucleo/sessao';
import { Entrar } from './entrar';

function preencher(pagina: HTMLElement, seletor: string, valor: string): void {
  const campo = pagina.querySelector<HTMLInputElement>(seletor)!;
  campo.value = valor;
  campo.dispatchEvent(new Event('input'));
}

describe('Entrar', () => {
  const sessao = { entrar: vi.fn(), entrarComoVisitante: vi.fn() };
  let pagina: HTMLElement;
  let navegar: MockInstance<Router['navigateByUrl']>;

  async function abrir(parametros: Record<string, string> = {}): Promise<void> {
    TestBed.overrideProvider(ActivatedRoute, {
      useValue: { snapshot: { queryParamMap: convertToParamMap(parametros) } },
    });
    navegar = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const fixture = TestBed.createComponent(Entrar);
    await fixture.whenStable();
    pagina = fixture.nativeElement as HTMLElement;
  }

  beforeEach(async () => {
    sessao.entrar.mockReset();
    sessao.entrarComoVisitante.mockReset();

    await TestBed.configureTestingModule({
      imports: [Entrar],
      providers: [provideRouter([]), { provide: Sessao, useValue: sessao }],
    }).compileComponents();
  });

  it('entra com e-mail e senha e vai para os grupos', async () => {
    await abrir();
    sessao.entrar.mockResolvedValue(undefined);

    preencher(pagina, '#email', 'ana@exemplo.com');
    preencher(pagina, '#senha', 'senha-forte-123');
    pagina.querySelector('form')!.dispatchEvent(new Event('submit'));

    await vi.waitFor(() => expect(navegar).toHaveBeenCalledWith('/grupos'));
    expect(sessao.entrar).toHaveBeenCalledWith('ana@exemplo.com', 'senha-forte-123');
  });

  it('não chama a API com o formulário vazio', async () => {
    await abrir();

    pagina.querySelector('form')!.dispatchEvent(new Event('submit'));

    expect(sessao.entrar).not.toHaveBeenCalled();
  });

  it('mostra a mensagem da API quando o login falha', async () => {
    await abrir();
    sessao.entrar.mockRejectedValue(
      new HttpErrorResponse({ status: 401, error: { detail: 'E-mail ou senha incorretos.' } }),
    );

    preencher(pagina, '#email', 'ana@exemplo.com');
    preencher(pagina, '#senha', 'senha-errada');
    pagina.querySelector('form')!.dispatchEvent(new Event('submit'));

    await vi.waitFor(() =>
      expect(pagina.querySelector('[role="alert"]')?.textContent).toContain('E-mail ou senha incorretos.'),
    );
    expect(navegar).not.toHaveBeenCalled();
  });

  it('entra como visitante e vai para os grupos', async () => {
    await abrir();
    sessao.entrarComoVisitante.mockResolvedValue(undefined);

    pagina.querySelector<HTMLButtonElement>('.visitante button')!.click();

    await vi.waitFor(() => expect(navegar).toHaveBeenCalledWith('/grupos'));
  });

  it('mostra o erro da conta de visitante junto do botão de visitante, não no formulário', async () => {
    await abrir();
    sessao.entrarComoVisitante.mockRejectedValue(new HttpErrorResponse({ status: 0 }));

    pagina.querySelector<HTMLButtonElement>('.visitante button')!.click();

    await vi.waitFor(() =>
      expect(pagina.querySelector('.visitante [role="alert"]')?.textContent).toContain('Não foi possível falar com o servidor'),
    );
    expect(pagina.querySelector('form [role="alert"]')).toBeNull();
  });

  it('volta para o convite depois de entrar, sem oferecer a conta de visitante', async () => {
    await abrir({ voltar: '/convite/T7HtbKtcwAKp' });
    sessao.entrar.mockResolvedValue(undefined);

    expect(pagina.querySelector('.aviso')?.textContent).toContain('aceitar o convite');
    expect(pagina.querySelector('.visitante')).toBeNull();

    preencher(pagina, '#email', 'ana@exemplo.com');
    preencher(pagina, '#senha', 'senha-forte-123');
    pagina.querySelector('form')!.dispatchEvent(new Event('submit'));

    await vi.waitFor(() => expect(navegar).toHaveBeenCalledWith('/convite/T7HtbKtcwAKp'));
  });
});
