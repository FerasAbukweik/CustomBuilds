import { Routes } from '@angular/router';
import { adminGuard } from './core/guards/admin.guard';

function loadOrderTracking() {
  return import('./features/order-tracking/order-tracking').then((m) => m.OrderTracking);
}

export const routes: Routes = [
  {
    path: 'admin',
    canActivate: [adminGuard],
    loadComponent() {
      return import('./layout/admin/admin-layout').then((m) => m.AdminLayout);
    },
    loadChildren() {
      return import('./features/admin/admin.routes').then((m) => m.adminRoutes);
    },
  },
  {
    path: '',
    loadComponent() {
      return import('./layout/main/main-layout').then((m) => m.MainLayout);
    },
    children: [
      {
        path: '',
        loadComponent() {
          return import('./features/home/home').then((m) => m.Home);
        },
      },
      {
        path: 'customize/designs',
        data: { storefrontFooter: true },
        loadComponent() {
          return import('./features/designs/designs').then((m) => m.Designs);
        },
      },
      {
        path: 'customize',
        loadComponent() {
          return import('./features/customize/customize').then((m) => m.Customize);
        },
      },
      {
        path: 'accessories',
        data: { storefrontFooter: true },
        loadComponent() {
          return import('./features/shop/shop').then((m) => m.Shop);
        },
      },
      {
        path: 'accessories/:id',
        data: { storefrontFooter: true },
        loadComponent() {
          return import('./features/detail/detail').then((m) => m.Detail);
        },
      },
      {
        path: 'cart',
        data: { storefrontFooter: true, designCatalog: true },
        loadComponent() {
          return import('./features/cart/cart').then((m) => m.Cart);
        },
      },
      {
        path: 'checkout',
        data: { storefrontFooter: true },
        loadComponent() {
          return import('./features/checkout/checkout').then((m) => m.Checkout);
        },
      },
      {
        path: 'order/:orderId',
        loadComponent() {
          return import('./features/order-items/order-items').then((m) => m.OrderItems);
        },
      },
      { path: 'orders', data: { storefrontFooter: true }, loadComponent: loadOrderTracking },
      { path: 'orders/:id', data: { storefrontFooter: true }, loadComponent: loadOrderTracking },
    ],
  },
  { path: '**', redirectTo: '' },
];
