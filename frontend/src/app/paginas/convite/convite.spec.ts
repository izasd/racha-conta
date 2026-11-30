import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import type { MockInstance } from 'vitest';
import { Convite } from './convite';

describe('Convite', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<Convite>;
  let navegar: MockInstance<Router['navigate']>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [Convite],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });

    http = TestBed.inject(HttpTestingController);
    navegar = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(Convite);
    fixture.componentRef.setInput('codigo', 'T7HtbKtcwAKp');
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  const texto = () => (fixture.nativeElement as HTMLElement).textContent?.replace(/\s+/g, ' ').trim();

  it('entra no grupo e vai para a página dele', async () => {
    const entrar = http.expectOne({ method: 'POST', url: '/api/grupos/entrar/T7HtbKtcwAKp' });
    entrar.flush({ id: 'g1', nome: 'Viagem', codigoConvite: 'T7HtbKtcwAKp', criadoPorId: 'x', criadoEm: '', membros: [] });

    await vi.waitFor(() => expect(navegar).toHaveBeenCalledWith(['/grupos', 'g1'], { replaceUrl: true }));
  });

  it('explica quando o convite não vale', async () => {
    http
      .expectOne('/api/grupos/entrar/T7HtbKtcwAKp')
      .flush({ detail: 'Convite inválido. Confira o link ou peça um novo a alguém do grupo.' }, { status: 404, statusText: 'Not Found' });

    await vi.waitFor(() => expect(texto()).toContain('Convite inválido. Confira o link'));
    expect(navegar).not.toHaveBeenCalled();
  });

  it('mostra o motivo quando a API recusa a entrada', async () => {
    http
      .expectOne('/api/grupos/entrar/T7HtbKtcwAKp')
      .flush(
        { detail: 'Contas de visitante não entram em outros grupos. Crie uma conta para usar este convite.' },
        { status: 403, statusText: 'Forbidden' },
      );

    await vi.waitFor(() => expect(texto()).toContain('Contas de visitante não entram em outros grupos.'));
  });
});
