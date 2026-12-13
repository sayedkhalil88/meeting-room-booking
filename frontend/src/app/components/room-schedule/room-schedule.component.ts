import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Subscription, combineLatest } from 'rxjs';
import { Booking } from '../../models/booking.model';
import { Room } from '../../models/room.model';
import { BookingService } from '../../services/booking.service';
import { RoomService } from '../../services/room.service';
import { formatLocalDate, formatTimeDisplay } from '../../utils/booking-time.validator';
import { BookingFormComponent } from '../booking-form/booking-form.component';

@Component({
  selector: 'app-room-schedule',
  standalone: true,
  imports: [RouterLink, BookingFormComponent],
  templateUrl: './room-schedule.component.html',
  styleUrl: './room-schedule.component.css'
})
export class RoomScheduleComponent implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly roomService = inject(RoomService);
  private readonly bookingService = inject(BookingService);

  private routeSub?: Subscription;

  rooms: Room[] = [];
  roomId = 0;
  selectedDate = formatLocalDate();
  prefillDate: string | null = null;
  prefillStartTime: string | null = null;
  prefillEndTime: string | null = null;

  bookings: Booking[] = [];
  isLoadingBookings = false;
  bookingsError: string | null = null;

  bookingPendingCancel: Booking | null = null;
  isCancelling = false;
  cancelError: string | null = null;

  ngOnInit(): void {
    this.loadRooms();

    this.routeSub = combineLatest([this.route.paramMap, this.route.queryParamMap]).subscribe(
      ([params, queryParams]) => {
        const parsedId = Number(params.get('id'));
        if (!Number.isInteger(parsedId) || parsedId <= 0) {
          this.roomId = 0;
          this.bookings = [];
          this.bookingsError = 'Invalid room ID.';
          return;
        }

        const dateParam = queryParams.get('date');
        const startParam = queryParams.get('startTime');
        const endParam = queryParams.get('endTime');

        if (dateParam && /^\d{4}-\d{2}-\d{2}$/.test(dateParam)) {
          this.selectedDate = dateParam;
          this.prefillDate = dateParam;
        } else {
          this.prefillDate = null;
        }

        this.prefillStartTime = startParam && /^\d{2}:\d{2}$/.test(startParam) ? startParam : null;
        this.prefillEndTime = endParam && /^\d{2}:\d{2}$/.test(endParam) ? endParam : null;

        this.roomId = parsedId;
        this.loadBookings();
      }
    );
  }

  ngOnDestroy(): void {
    this.routeSub?.unsubscribe();
  }

  get selectedRoom(): Room | undefined {
    return this.rooms.find((r) => r.id === this.roomId);
  }

  formatTime(isoDateTime: string): string {
    return formatTimeDisplay(isoDateTime);
  }

  onRoomChange(event: Event): void {
    const target = event.target as HTMLSelectElement;
    const nextRoomId = Number(target.value);
    if (Number.isInteger(nextRoomId) && nextRoomId > 0) {
      this.router.navigate(['/rooms', nextRoomId]);
    }
  }

  onDateChange(event: Event): void {
    const target = event.target as HTMLInputElement;
    if (target.value) {
      this.selectedDate = target.value;
      this.prefillDate = null;
      this.loadBookings();
    }
  }

  onBookingCreated(bookedDate: string): void {
    this.selectedDate = bookedDate;
    this.loadBookings();
  }

  requestCancel(booking: Booking): void {
    this.bookingPendingCancel = booking;
    this.cancelError = null;
  }

  dismissCancel(): void {
    if (this.isCancelling) {
      return;
    }
    this.bookingPendingCancel = null;
    this.cancelError = null;
  }

  confirmCancel(): void {
    if (!this.bookingPendingCancel || this.isCancelling) {
      return;
    }

    this.isCancelling = true;
    this.cancelError = null;

    this.bookingService.cancelBooking(this.bookingPendingCancel.id).subscribe({
      next: () => {
        this.isCancelling = false;
        this.bookingPendingCancel = null;
        this.loadBookings();
      },
      error: (err: Error) => {
        this.isCancelling = false;
        this.cancelError = err.message;
      }
    });
  }

  loadBookings(): void {
    if (this.roomId <= 0) {
      return;
    }

    this.isLoadingBookings = true;
    this.bookingsError = null;

    this.roomService.getRoomBookings(this.roomId, this.selectedDate).subscribe({
      next: (bookings) => {
        this.bookings = bookings;
        this.isLoadingBookings = false;
      },
      error: (err: Error) => {
        this.bookings = [];
        this.bookingsError = err.message;
        this.isLoadingBookings = false;
      }
    });
  }

  private loadRooms(): void {
    this.roomService.getRooms().subscribe({
      next: (rooms) => {
        this.rooms = rooms;
      },
      error: () => {
        // Schedule fetch displays the primary error state if backend is unreachable.
      }
    });
  }
}
