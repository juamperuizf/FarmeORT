import { AsyncPipe, DatePipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute } from '@angular/router';
import { catchError, finalize, forkJoin, map, Observable, of, startWith } from 'rxjs';
import { apiErrorMessage } from '../../platform/http/api-error';
import { SkillsApiService } from '../skills/services/skills-api.service';
import { TournamentsApiService } from '../tournaments/services/tournaments-api.service';
import { AuditedEntity, AuditEntryResponse, auditedEntityLabels } from './models/audit-entry.model';
import { AuditApiService } from './services/audit-api.service';

interface EntityOption {
  id: string;
  label: string;
}

interface OptionsState {
  loading: boolean;
  error: string | null;
  options: Record<AuditedEntity, EntityOption[]>;
}

const emptyOptions: Record<AuditedEntity, EntityOption[]> = { Tournament: [], Skill: [] };

const fromBeforeTo: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
  const from = group.get('from')?.value as string;
  const to = group.get('to')?.value as string;
  if (!from || !to) {
    return null;
  }

  return new Date(from) < new Date(to) ? null : { fromNotBeforeTo: true };
};

function toLocalInput(date: Date): string {
  const shifted = new Date(date.getTime() - date.getTimezoneOffset() * 60000);
  return shifted.toISOString().slice(0, 16);
}

function endOfToday(): Date {
  const today = new Date();
  today.setHours(23, 59, 0, 0);
  return today;
}

@Component({
  selector: 'app-audit',
  imports: [
    AsyncPipe,
    DatePipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressBarModule,
    MatSelectModule,
  ],
  templateUrl: './audit.component.html',
  styleUrl: './audit.component.css',
})
export class AuditComponent {
  private readonly api = inject(AuditApiService);
  private readonly tournaments = inject(TournamentsApiService);
  private readonly skills = inject(SkillsApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly builder = inject(NonNullableFormBuilder);

  protected readonly entityLabels = auditedEntityLabels;
  protected readonly entities: AuditedEntity[] = ['Tournament', 'Skill'];
  protected readonly searching = signal(false);
  protected readonly searchError = signal<string | null>(null);
  protected readonly entries = signal<AuditEntryResponse[] | null>(null);
  protected readonly form = this.builder.group(
    {
      entity: [this.initialEntity(), Validators.required],
      entityId: [this.route.snapshot.queryParamMap.get('entityId') ?? '', Validators.required],
      from: [toLocalInput(new Date(Date.now() - 7 * 24 * 60 * 60 * 1000)), Validators.required],
      to: [toLocalInput(endOfToday()), Validators.required],
    },
    { validators: fromBeforeTo },
  );

  protected readonly options$: Observable<OptionsState> = forkJoin({
    Tournament: this.tournaments.getAll({}).pipe(
      map((tournaments) =>
        tournaments.map((tournament) => ({
          id: tournament.id,
          label: `${tournament.name} (${tournament.code})`,
        })),
      ),
    ),
    Skill: this.skills
      .getAll({})
      .pipe(
        map((skills) =>
          skills.map((skill) => ({ id: skill.id, label: `${skill.name} (${skill.code})` })),
        ),
      ),
  }).pipe(
    map((options) => ({ loading: false, error: null, options })),
    catchError((error) =>
      of({ loading: false, error: apiErrorMessage(error), options: emptyOptions }),
    ),
    startWith({ loading: true, error: null, options: emptyOptions }),
  );

  protected changeEntity(): void {
    this.form.controls.entityId.setValue('');
    this.entries.set(null);
  }

  protected search(): void {
    if (this.searching()) {
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.entries.set(null);
      this.searchError.set(
        this.form.hasError('fromNotBeforeTo')
          ? 'La fecha y hora desde debe ser anterior a la fecha y hora hasta.'
          : 'Completá la entidad, el elemento y el rango de fechas.',
      );
      return;
    }

    const value = this.form.getRawValue();
    this.searching.set(true);
    this.searchError.set(null);
    this.api
      .getEntries({
        entity: value.entity,
        entityId: value.entityId,
        from: new Date(value.from).toISOString(),
        to: new Date(value.to).toISOString(),
      })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.searching.set(false)),
      )
      .subscribe({
        next: (entries) => this.entries.set(entries),
        error: (error: unknown) => {
          this.entries.set(null);
          this.searchError.set(apiErrorMessage(error));
        },
      });
  }

  private initialEntity(): AuditedEntity {
    return this.route.snapshot.queryParamMap.get('entity') === 'Skill' ? 'Skill' : 'Tournament';
  }
}
