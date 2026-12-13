import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { BookingService } from '../../services/booking.service';
import {
  bookingTimeSlotValidator,
  combineDateAndTime,
  formatLocalDate,
  nonWhitespaceValidator
} from '../../utils/booking-time.validator';

@Component({
  selector: 'app-booking-form',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './booking-form.component.html',
  styleUrl: './booking-form.component.css'
})
export class BookingFormComponent implements OnChanges {
  private readonly fb = inject(FormBuilder);
  private readonly bookingService = inject(BookingService);

  @Input({ required: true }) roomId!: number;
  @Input() selectedDate = formatLocalDate();
  @Input() prefillDate: string | null = null;
  @Input() prefillStartTime: string | null = null;
  @Input() prefillEndTime: string | null = null;

  @Output() bookingCreated = new EventEmitter<string>();

  isSubmitting = false;
  apiError: string | null = null;
  successMessage: string | null = null;

  readonly form = this.fb.group(
    {
      title: ['', [nonWhitespaceValidator(), Validators.maxLength(200)]],
      bookedBy: ['', [nonWhitespaceValidator(), Validators.maxLength(150)]],
      date: [formatLocalDate(), [Validators.required]],
      startTime: ['09:00', [Validators.required]],
      endTime: ['10:00', [Validators.required]]
    },
    { validators: [bookingTimeSlotValidator()] }
  );

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['roomId']) {
      this.apiError = null;
      this.successMessage = null;
    }

    if (changes['prefillDate'] && this.prefillDate) {
      this.form.patchValue({ date: this.prefillDate });
    } else if (changes['selectedDate'] && this.selectedDate && !this.prefillDate) {
      this.form.patchValue({ date: this.selectedDate });
    }

    if (changes['prefillStartTime'] && this.prefillStartTime) {
      this.form.patchValue({ startTime: this.prefillStartTime });
    }

    if (changes['prefillEndTime'] && this.prefillEndTime) {
      this.form.patchValue({ endTime: this.prefillEndTime });
    }
  }

  get timeSlotError(): string | null {
    const hasInteracted =
      this.form.touched ||
      this.form.get('date')?.dirty ||
      this.form.get('startTime')?.dirty ||
      this.form.get('endTime')?.dirty;

    if (!hasInteracted) {
      return null;
    }

    return (this.form.errors?.['timeSlotError'] as string | undefined) ?? null;
  }

  onSubmit(): void {
    this.apiError = null;
    this.successMessage = null;

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { title, bookedBy, date, startTime, endTime } = this.form.getRawValue();
    if (!title || !bookedBy || !date || !startTime || !endTime) {
      return;
    }

    this.isSubmitting = true;

    this.bookingService
      .createBooking({
        roomId: this.roomId,
        title: title.trim(),
        bookedBy: bookedBy.trim(),
        startTime: combineDateAndTime(date, startTime),
        endTime: combineDateAndTime(date, endTime)
      })
      .subscribe({
        next: () => {
          this.isSubmitting = false;
          this.successMessage = 'Booking created successfully.';
          this.form.patchValue({ title: '', bookedBy: '' });
          this.form.get('title')?.markAsUntouched();
          this.form.get('bookedBy')?.markAsUntouched();
          this.bookingCreated.emit(date);
        },
        error: (err: Error) => {
          this.isSubmitting = false;
          this.apiError = err.message;
        }
      });
  }
}
