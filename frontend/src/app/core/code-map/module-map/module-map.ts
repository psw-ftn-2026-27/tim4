import { httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ModuleMapDto } from '../code-map-dto';
import { ModuleGraph } from '../module-graph/module-graph';

// The administrator's map of the modules (CodeMap): who calls whom through the contracts, the most
// used and the unused contract methods, and the modules that depend on each other in a circle. A
// click on a module shows its arrows and the methods behind them beside the graph.
@Component({
  imports: [ModuleGraph, RouterLink],
  selector: 'app-module-map',
  styleUrl: './module-map.scss',
  templateUrl: './module-map.html',
})
export class ModuleMap {
  protected readonly map = httpResource<ModuleMapDto>(() => '/api/code-map/modules');
  protected readonly selected = signal<string | null>(null);

  protected readonly calls = computed(() =>
    (this.map.value()?.links ?? []).filter((link) => link.from === this.selected()),
  );
  protected readonly callers = computed(() =>
    (this.map.value()?.links ?? []).filter((link) => link.to === this.selected()),
  );
}
