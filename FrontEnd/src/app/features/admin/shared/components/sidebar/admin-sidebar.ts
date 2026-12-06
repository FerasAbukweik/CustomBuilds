import { Component, signal } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { ThemeToggle } from '../../../../../shared/components/theme-toggle/theme-toggle';

@Component({
  selector: 'cb-admin-sidebar',
  imports: [RouterLink, RouterLinkActive, ThemeToggle],
  templateUrl: './admin-sidebar.html',
})
export class AdminSidebar {
  protected readonly menuOpen = signal(false);
  protected readonly sections = [
    { label: 'Overview', route: '/admin/overview' },
    { label: 'Orders', route: '/admin/orders' },
    { label: 'Controller Parts', route: '/admin/controller-parts' },
    { label: 'Designs', route: '/admin/designs' },
    { label: 'Accessories', route: '/admin/accessories' },
    { label: 'Customers', route: '/admin/customers' },
  ];
}
