import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { IonSkeletonText } from '@ionic/angular/ion-skeleton-text';
import { TranslocoPipe } from '@jsverse/transloco';

/** Static placeholder in the shape of list items (no shimmer). */
@Component({
  selector: 'app-skeleton-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [IonSkeletonText, TranslocoPipe],
  styleUrl: './skeleton-list.component.scss',
  template: `
    <div
      class="skeleton"
      role="status"
      aria-busy="true"
      [attr.aria-label]="'common.loading' | transloco"
    >
      @for (row of items(); track row) {
        <div class="skeleton__row" data-skeleton-row>
          <ion-skeleton-text [animated]="false" class="skeleton__avatar" />
          <div class="skeleton__lines">
            <ion-skeleton-text [animated]="false" class="skeleton__line" />
            <ion-skeleton-text [animated]="false" class="skeleton__line skeleton__line--short" />
          </div>
        </div>
      }
    </div>
  `,
})
export class AppSkeletonList {
  readonly rows = input<number>(5);
  protected readonly items = computed(() => Array.from({ length: this.rows() }, (_, i) => i));
}
