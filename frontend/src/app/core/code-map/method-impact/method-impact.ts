import { httpResource } from '@angular/common/http';
import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MethodImpactDto } from '../code-map-dto';

// Who would be affected by changing one method: the contract methods it reaches and the places in
// other modules that call them. The method is in the address, so the page can be sent to a teammate.
@Component({
  imports: [RouterLink],
  selector: 'app-method-impact',
  styleUrl: './method-impact.scss',
  templateUrl: './method-impact.html',
})
export class MethodImpact {
  readonly method = input('');

  protected readonly impact = httpResource<MethodImpactDto>(() => ({
    url: '/api/code-map/methods/impact',
    params: { method: this.method() },
  }));
}
