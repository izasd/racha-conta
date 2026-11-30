import { Routes } from '@angular/router';
import { somenteAnonimo, somenteAutenticado } from './nucleo/guardas';

// Cada página é carregada só quando é aberta, para o primeiro carregamento ficar leve.
export const routes: Routes = [
  {
    path: 'entrar',
    title: 'Entrar | RachaConta',
    canActivate: [somenteAnonimo],
    loadComponent: () => import('./paginas/entrar/entrar').then((m) => m.Entrar),
  },
  {
    path: 'cadastro',
    title: 'Criar conta | RachaConta',
    canActivate: [somenteAnonimo],
    loadComponent: () => import('./paginas/cadastro/cadastro').then((m) => m.Cadastro),
  },
  {
    path: 'grupos',
    title: 'Seus grupos | RachaConta',
    canActivate: [somenteAutenticado],
    loadComponent: () => import('./paginas/grupos/grupos').then((m) => m.Grupos),
  },
  {
    // O título muda para o nome do grupo quando ele carrega.
    path: 'grupos/:id',
    title: 'Grupo | RachaConta',
    canActivate: [somenteAutenticado],
    loadComponent: () => import('./paginas/grupo/grupo').then((m) => m.PaginaDoGrupo),
  },
  {
    path: 'grupos/:id/despesas/nova',
    title: 'Lançar despesa | RachaConta',
    canActivate: [somenteAutenticado],
    loadComponent: () => import('./paginas/despesa/despesa').then((m) => m.FormularioDeDespesa),
  },
  {
    path: 'grupos/:id/despesas/:despesaId',
    title: 'Editar despesa | RachaConta',
    canActivate: [somenteAutenticado],
    loadComponent: () => import('./paginas/despesa/despesa').then((m) => m.FormularioDeDespesa),
  },
  {
    // Vindo de uma sugestão: ?de=...&para=...&valor=... (em centavos).
    path: 'grupos/:id/pagamentos/novo',
    title: 'Registrar pagamento | RachaConta',
    canActivate: [somenteAutenticado],
    loadComponent: () => import('./paginas/pagamento/pagamento').then((m) => m.FormularioDePagamento),
  },
  {
    path: 'convite/:codigo',
    title: 'Convite | RachaConta',
    canActivate: [somenteAutenticado],
    loadComponent: () => import('./paginas/convite/convite').then((m) => m.Convite),
  },
  { path: '', pathMatch: 'full', redirectTo: 'grupos' },
  { path: '**', redirectTo: 'grupos' },
];
