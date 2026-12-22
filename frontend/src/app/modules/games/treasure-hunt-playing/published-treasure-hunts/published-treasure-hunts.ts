import { httpResource } from '@angular/common/http';
import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PublishedTreasureHuntDto } from '../../api/games-api-types';

@Component({
  imports: [RouterLink],
  selector: 'app-published-treasure-hunts',
  templateUrl: './published-treasure-hunts.html',
  styleUrl: './published-treasure-hunts.scss',
})
export class PublishedTreasureHunts {
  protected readonly hunts = httpResource<PublishedTreasureHuntDto[]>(
    () => '/api/games/treasure-hunts/published',
  );
}
