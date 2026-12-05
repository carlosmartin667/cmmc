import { Component, ElementRef, inject, viewChild } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { Appearance, Theme } from '../core/services/appearance';
import { Icon, IconName } from './icon';

@Component({
  selector: 'app-preferences-dialog',
  imports: [Icon, ReactiveFormsModule],
  template: `
    <dialog #dialog class="workspace-dialog" aria-labelledby="preferences-title">
      <div class="dialog-heading">
        <div>
          <h2 id="preferences-title">Apariencia</h2>
          <p class="text-secondary mb-0">Elige cómo se muestra CMMC en este navegador.</p>
        </div>
        <button class="btn btn-icon btn-ghost-secondary" type="button" aria-label="Cerrar" (click)="dialog.close()">
          <app-icon name="x" />
        </button>
      </div>
      <form [formGroup]="form" (ngSubmit)="save(); dialog.close()">
        <fieldset class="theme-options">
          <legend class="visually-hidden">Tema visual</legend>
          @for (option of options; track option.value) {
            <label class="theme-option">
              <input class="form-check-input" type="radio" formControlName="theme" [value]="option.value" />
              <app-icon [name]="option.icon" /><span>{{ option.label }}</span>
            </label>
          }
        </fieldset>
        <div class="dialog-actions">
          <button class="btn btn-ghost-secondary" type="button" (click)="dialog.close()">Cancelar</button>
          <button class="btn btn-primary" type="submit">Guardar preferencia</button>
        </div>
      </form>
    </dialog>
  `,
})
export class PreferencesDialog {
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');
  private readonly appearance = inject(Appearance);
  protected readonly form = new FormGroup({
    theme: new FormControl<Theme>('system', { nonNullable: true }),
  });
  protected readonly options: ReadonlyArray<{ value: Theme; label: string; icon: IconName }> = [
    { value: 'system', label: 'Sistema', icon: 'device-desktop' },
    { value: 'light', label: 'Claro', icon: 'sun' },
    { value: 'dark', label: 'Oscuro', icon: 'moon' },
  ];

  open(): void {
    this.form.controls.theme.setValue(this.appearance.theme());
    this.dialog().nativeElement.showModal();
  }

  protected save(): void {
    this.appearance.theme.set(this.form.controls.theme.getRawValue());
  }
}
