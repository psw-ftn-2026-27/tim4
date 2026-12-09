import { httpResource } from '@angular/common/http';
import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatDateTime, formatMinutes, formatProgress } from '../../../../shared/util/format';
import { MyDetailsDto } from '../../api/exploration-api-types';

// The overview of the details the tourist found across all their tours, opened from "Moja
// putovanja". The server counts everything; each tour links to the review of its counted session.
@Component({
  imports: [RouterLink],
  selector: 'app-my-details',
  styleUrl: './my-details.scss',
  templateUrl: './my-details.html',
})
export class MyDetails {
  // Without finds the server sends an empty overview, not an error.
  protected readonly overview = httpResource<MyDetailsDto>(
    () => '/api/exploration/tour-executions/my-details',
  );

  protected readonly formatDateTime = formatDateTime;
  protected readonly formatMinutes = formatMinutes;
  protected readonly formatProgress = formatProgress;
}
