import { httpResource } from '@angular/common/http';
import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { RivalDto } from '../../api/games-api-types';

// The explorer's rivals: one card for every opponent they finished a duel with, with the
// explorer's wins, losses and draws against them.
@Component({
  imports: [RouterLink],
  selector: 'app-rival-list',
  templateUrl: './rival-list.html',
  styleUrl: './rival-list.scss',
})
export class RivalList {
  protected readonly rivals = httpResource<RivalDto[]>(() => '/api/games/rivals');
}
