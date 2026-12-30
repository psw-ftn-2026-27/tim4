import { Component, input, output } from '@angular/core';
import { formatDateTime } from '../../../../shared/util/format';
import { PlanWarningDto } from '../../api/exploration-api-types';
import { reasonLabels } from '../plan-changes/plan-changes';

// The places left in the plan that may be closed, and why: the author changed them, or another
// tourist reported them today. One answer covers all of them.
@Component({
  selector: 'app-plan-warnings',
  styleUrl: './plan-warnings.scss',
  templateUrl: './plan-warnings.html',
})
export class PlanWarnings {
  readonly warnings = input.required<PlanWarningDto[]>();
  readonly pending = input(false);

  readonly accepted = output<void>();
  readonly declined = output<void>();

  protected readonly reasonLabels = reasonLabels;
  protected readonly formatDateTime = formatDateTime;
}
