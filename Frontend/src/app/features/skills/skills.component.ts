import { AsyncPipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { RouterLink } from '@angular/router';
import { BehaviorSubject, catchError, map, Observable, of, startWith, switchMap } from 'rxjs';
import { SessionStore } from '../../platform/auth/session.store';
import { UserRole } from '../../platform/auth/user-role';
import { apiErrorMessage } from '../../platform/http/api-error';
import { CollectionState } from '../../platform/http/collection-state';
import { QueryStatusComponent } from '../../shared/ui/query-status/query-status.component';
import { SkillQuery, SkillResponse } from './data-access/skill.model';
import { SkillsApiService } from './data-access/skills-api.service';

@Component({
  selector: 'app-skills',
  imports: [
    AsyncPipe,
    FormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    QueryStatusComponent,
    RouterLink,
  ],
  templateUrl: './skills.component.html',
  styleUrl: './skills.component.css',
})
export class SkillsComponent {
  private readonly api = inject(SkillsApiService);
  private readonly query = new BehaviorSubject<SkillQuery>({});

  protected name = '';
  protected category = '';
  protected difficulty: number | '' = '';
  protected activity: 'true' | 'false' | '' = '';
  protected readonly difficulties = [1, 2, 3, 4, 5];
  protected readonly isAdministrator =
    inject(SessionStore).current?.role === UserRole.Administrator;

  protected readonly state$: Observable<CollectionState<SkillResponse>> = this.query.pipe(
    switchMap((query) =>
      this.api.getAll(query).pipe(
        map((data) => ({ loading: false, data, error: null })),
        catchError((error) => of({ loading: false, data: [], error: apiErrorMessage(error) })),
        startWith({ loading: true, data: [], error: null }),
      ),
    ),
  );

  protected search(): void {
    this.query.next({
      name: this.name.trim() || undefined,
      category: this.category.trim() || undefined,
      difficulty: this.difficulty === '' ? undefined : this.difficulty,
      isActive: this.activity === '' ? undefined : this.activity === 'true',
    });
  }

  protected clear(): void {
    this.name = '';
    this.category = '';
    this.difficulty = '';
    this.activity = '';
    this.query.next({});
  }

  protected retry(): void {
    this.query.next(this.query.value);
  }
}
