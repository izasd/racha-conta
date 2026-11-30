import { Routes } from '@angular/router';
import { somenteAnonimo } from './nucleo/guardas';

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
  { path: '**', redirectTo: 'entrar' },
];
