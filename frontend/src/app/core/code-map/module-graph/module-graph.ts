import { Component, computed, input, output } from '@angular/core';
import { ModuleLinkDto } from '../code-map-dto';

// The drawing is 700 by 600 units; the modules stand on an ellipse around its middle.
const MIDDLE = { x: 350, y: 300 };
const RING = { x: 285, y: 260 };
// Half of a module's box and a little space, where an arrow starts and ends.
const EDGE = { x: 62, y: 25 };
// Two modules that call each other get two arrows, each moved this far to its own side.
const SIDE_STEP = 7;

interface Point {
  x: number;
  y: number;
}

interface Arrow {
  from: string;
  to: string;
  start: Point;
  end: Point;
}

// The modules as boxes on a circle and an arrow from each module to every module it calls.
// Clicking a box chooses the module; its arrows are highlighted.
@Component({
  selector: 'app-module-graph',
  styleUrl: './module-graph.scss',
  templateUrl: './module-graph.html',
})
export class ModuleGraph {
  readonly modules = input.required<string[]>();
  readonly links = input.required<ModuleLinkDto[]>();
  readonly selected = input<string | null>(null);
  readonly moduleClick = output<string>();

  protected readonly nodes = computed(() => {
    const modules = this.modules();
    return modules.map((name, index) => {
      const angle = (2 * Math.PI * index) / modules.length - Math.PI / 2;
      return {
        name,
        x: MIDDLE.x + RING.x * Math.cos(angle),
        y: MIDDLE.y + RING.y * Math.sin(angle),
      };
    });
  });

  protected readonly arrows = computed(() => {
    const places = new Map(this.nodes().map((node) => [node.name, node]));
    const arrows: Arrow[] = [];
    for (const link of this.links()) {
      const from = places.get(link.from);
      const to = places.get(link.to);
      if (!from || !to) continue;

      const way = { x: to.x - from.x, y: to.y - from.y };
      const length = Math.hypot(way.x, way.y);
      const aside = { x: (-way.y / length) * SIDE_STEP, y: (way.x / length) * SIDE_STEP };
      // The share of the way that lies under the box at either end.
      const covered = Math.min(EDGE.x / Math.abs(way.x), EDGE.y / Math.abs(way.y));
      arrows.push({
        from: link.from,
        to: link.to,
        start: {
          x: from.x + way.x * covered + aside.x,
          y: from.y + way.y * covered + aside.y,
        },
        end: { x: to.x - way.x * covered + aside.x, y: to.y - way.y * covered + aside.y },
      });
    }
    return arrows;
  });
}
