import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'cb-featured-accessory',
  host: { class: 'contents' },
  imports: [RouterLink],
  templateUrl: './featured-accessory.html',
})
export class FeaturedAccessory {}
