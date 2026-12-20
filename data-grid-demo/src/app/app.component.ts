import { ChangeDetectionStrategy, Component } from '@angular/core';
import { CaptureWorkspaceComponent } from './capture-workspace/capture-workspace.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CaptureWorkspaceComponent],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AppComponent {}
