import { ControllerType } from '../../../../core/models/controller-type';
import { Component, input } from '@angular/core';
import { PlatformData } from '../../../../core/models/platform-data.types';

@Component({
  selector: 'cb-hero-film',
  host: { class: 'contents' },
  styleUrl: './hero-film.css',
  templateUrl: './hero-film.html',
})
export class HeroFilm {
  protected readonly ControllerType = ControllerType;
  readonly platform = input.required<PlatformData>();
}
