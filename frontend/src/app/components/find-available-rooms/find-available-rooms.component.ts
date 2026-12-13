import { Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { Room } from '../../models/room.model';
import { RoomService } from '../../services/room.service';
import {
  bookingTimeSlotValidator,
  combineDateAndTime,
  formatLocalDate
} from '../../utils/booking-time.validator';

interface SearchedSlot {
  date: string;
  startTime: string;
  endTime: string;
  minCapacity: number;
}

@Component({
  selector: 'app-find-available-rooms',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './find-available-rooms.component.html',
  styleUrl: './find-available-rooms.component.css'
})
export class FindAvailableRoomsComponent {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly roomService = inject(RoomService);

  availableRooms: Room[] = [];
  hasSearched = false;
  isLoading = false;
  apiError: string | null = null;
  lastSearchedSlot: SearchedSlot | null = null;

  readonly form = this.fb.group(
    {
      date: [formatLocalDate(), [Validators.required]],
      startTime: ['09:00', [Validators.required]],
      endTime: ['10:00', [Validators.required]],
      minCapacity: [1 as number | null, [Validators.min(1)]]
    },
    { validators: [bookingTimeSlotValidator()] }
  );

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

  onSearch(): void {
    this.apiError = null;

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { date, startTime, endTime, minCapacity } = this.form.getRawValue();
    if (!date || !startTime || !endTime) {
      return;
    }

    const effectiveCapacity =
      minCapacity === null || minCapacity === undefined || Number.isNaN(Number(minCapacity))
        ? 1
        : Math.trunc(Number(minCapacity));

    const slot: SearchedSlot = {
      date,
      startTime,
      endTime,
      minCapacity: effectiveCapacity
    };

    this.isLoading = true;
    this.hasSearched = true;
    this.lastSearchedSlot = slot;

    this.roomService
      .getAvailableRooms(
        combineDateAndTime(date, startTime),
        combineDateAndTime(date, endTime),
        effectiveCapacity
      )
      .subscribe({
        next: (rooms) => {
          this.availableRooms = rooms;
          this.isLoading = false;
        },
        error: (err: Error) => {
          this.availableRooms = [];
          this.apiError = err.message;
          this.isLoading = false;
        }
      });
  }

  bookRoom(room: Room): void {
    if (!this.lastSearchedSlot) {
      this.router.navigate(['/rooms', room.id]);
      return;
    }

    this.router.navigate(['/rooms', room.id], {
      queryParams: {
        date: this.lastSearchedSlot.date,
        startTime: this.lastSearchedSlot.startTime,
        endTime: this.lastSearchedSlot.endTime
      }
    });
  }
}
