import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormRecord, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { apiErrorMessage } from '../../platform/http/api-error';
import { QueryStatusComponent } from '../../shared/ui/query-status/query-status.component';
import { ImporterResponse, ImportSkillsResponse } from './models/skill-import.model';
import { SkillImportersApiService } from './services/skill-importers-api.service';

@Component({
  selector: 'app-skill-imports',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressBarModule,
    MatSelectModule,
    QueryStatusComponent,
    RouterLink,
  ],
  templateUrl: './skill-imports.component.html',
  styleUrl: './skill-imports.component.css',
})
export class SkillImportsComponent {
  private readonly api = inject(SkillImportersApiService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly importers = signal<ImporterResponse[]>([]);
  protected readonly loading = signal(false);
  protected readonly loadError = signal<string | null>(null);
  protected readonly selectedImporter = signal<ImporterResponse | null>(null);
  protected readonly pending = signal(false);
  protected readonly submitError = signal<string | null>(null);
  protected readonly uncertainResult = signal(false);
  protected readonly report = signal<ImportSkillsResponse | null>(null);
  protected readonly unsupportedParameters = signal(false);
  protected readonly importerControl = new FormControl('', {
    nonNullable: true,
    validators: Validators.required,
  });
  protected parameters = new FormRecord<FormControl<string>>({});

  constructor() {
    this.loadImporters();
  }

  protected loadImporters(): void {
    if (this.loading() || this.pending()) {
      return;
    }

    this.loading.set(true);
    this.loadError.set(null);
    this.api
      .getAll()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: (importers) => {
          this.importers.set(importers);
          this.importerControl.reset();
          this.selectImporter('');
        },
        error: (error: unknown) => this.loadError.set(apiErrorMessage(error)),
      });
  }

  protected selectImporter(name: string): void {
    if (this.pending()) {
      return;
    }

    const importer = this.importers().find((candidate) => candidate.name === name) ?? null;
    this.selectedImporter.set(importer);
    this.report.set(null);
    this.submitError.set(null);
    this.uncertainResult.set(false);
    this.unsupportedParameters.set(
      importer?.parameters.some((parameter) => !['Text', 'FilePath'].includes(parameter.type)) ??
        false,
    );
    this.parameters = new FormRecord(
      Object.fromEntries(
        (importer?.parameters ?? []).map((parameter) => [
          parameter.name,
          new FormControl('', {
            nonNullable: true,
            validators: parameter.isRequired ? [Validators.required, Validators.pattern(/\S/)] : [],
          }),
        ]),
      ),
    );
  }

  protected submit(): void {
    this.importerControl.markAsTouched();
    this.parameters.markAllAsTouched();
    const importer = this.selectedImporter();
    if (
      !importer ||
      this.parameters.invalid ||
      this.pending() ||
      this.loading() ||
      this.unsupportedParameters() ||
      this.report()
    ) {
      return;
    }

    this.pending.set(true);
    this.importerControl.disable();
    this.submitError.set(null);
    this.uncertainResult.set(false);
    this.api
      .import(importer.name, { values: this.parameters.getRawValue() })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.pending.set(false);
          this.importerControl.enable();
        }),
      )
      .subscribe({
        next: (report) => this.report.set(report),
        error: (error: unknown) => {
          this.submitError.set(apiErrorMessage(error));
          this.uncertainResult.set(
            error instanceof HttpErrorResponse && (error.status === 0 || error.status >= 500),
          );
        },
      });
  }

  protected startAnotherImport(): void {
    this.report.set(null);
    this.parameters.reset();
  }
}
