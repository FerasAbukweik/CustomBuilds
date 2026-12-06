import { FeaturedAccessory } from './components/featured-accessory/featured-accessory';
import { HeroFilm } from './components/hero-film/hero-film';
import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PlatformService } from '../../core/services/local/platform.service';
import { startHomeMotion } from './home-motion';

@Component({
  selector: 'cb-home',
  imports: [FeaturedAccessory, HeroFilm, RouterLink],
  templateUrl: './home.html',
  styleUrl: './home.css',
})
export class Home {
  protected readonly platform = inject(PlatformService);
  readonly data = this.platform.data;

  private cleanup?: () => void;

  ngAfterViewInit() {
    this.cleanup = startHomeMotion();
  }

  ngOnDestroy() {
    this.cleanup?.();
  }
}
