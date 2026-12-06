import type { Routes } from '@angular/router';

export const adminRoutes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'overview' },
  {
    path: 'overview',
    title: 'Admin Overview | CustomBuilds',
    loadComponent() {
      return import('./overview/admin-overview').then((m) => m.AdminOverview);
    },
  },
  {
    path: 'orders',
    title: 'Admin Orders | CustomBuilds',
    loadComponent() {
      return import('./orders/admin-orders').then((m) => m.AdminOrders);
    },
  },
  {
    path: 'controller-parts',
    title: 'Controller Parts | CustomBuilds',
    loadComponent() {
      return import('./controller-parts/controller-parts').then((m) => m.ControllerParts);
    },
  },
  {
    path: 'designs',
    title: 'Admin Designs | CustomBuilds',
    loadComponent() {
      return import('./designs/admin-designs').then((m) => m.AdminDesigns);
    },
  },
  {
    path: 'accessories',
    title: 'Admin Accessories | CustomBuilds',
    loadComponent() {
      return import('./accessories/admin-accessories').then((m) => m.AdminAccessories);
    },
  },
  {
    path: 'customers',
    title: 'Admin Customers | CustomBuilds',
    loadComponent() {
      return import('./customers/admin-customers').then((m) => m.AdminCustomers);
    },
  },
];
