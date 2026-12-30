import { httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../shared/api/page-result';
import { MethodDto, ModuleMapDto } from '../code-map-dto';

const PAGE_SIZE = 20;

// Search for a method by a part of its name and by module, before changing it. An empty module
// means every module.
@Component({
  imports: [FormField, RouterLink],
  selector: 'app-impact-search',
  styleUrl: './impact-search.scss',
  templateUrl: './impact-search.html',
})
export class ImpactSearch {
  private readonly model = signal({ text: '', module: '' });
  protected readonly filterForm = form(this.model);

  // What was last submitted; typing alone does not search.
  private readonly filter = signal({ text: '', module: '' });
  protected readonly page = signal(1);

  protected readonly map = httpResource<ModuleMapDto>(() => '/api/code-map/modules');
  protected readonly methods = httpResource<PageResult<MethodDto>>(() => ({
    url: '/api/code-map/methods',
    params: { ...this.filter(), page: this.page(), pageSize: PAGE_SIZE },
  }));

  protected readonly pageCount = computed(() =>
    Math.max(1, Math.ceil((this.methods.value()?.totalCount ?? 0) / PAGE_SIZE)),
  );

  protected search(event: Event): void {
    event.preventDefault();
    this.filter.set(this.model());
    this.page.set(1);
  }

  protected changePage(change: number): void {
    const page = this.page() + change;
    if (page >= 1 && page <= this.pageCount()) {
      this.page.set(page);
    }
  }
}
