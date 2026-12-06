import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AdminSidebar } from '../../features/admin/shared/components/sidebar/admin-sidebar';

@Component({
  selector: 'cb-admin-layout',
  imports: [AdminSidebar, RouterOutlet],
  templateUrl: './admin-layout.html',
})
export class AdminLayout {}
