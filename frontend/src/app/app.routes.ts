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
  { path: '', pathMatch: 'full', redirectTo: 'grupos' },
  { path: '**', redirectTo: 'grupos' },
];
