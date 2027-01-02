import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';

@Component({
  imports: [RouterOutlet, TranslocoPipe],
  selector: 'app-root',
  templateUrl: './app.html',
})
export class App {}
