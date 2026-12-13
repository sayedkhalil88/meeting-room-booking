import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, catchError, throwError } from 'rxjs';
import { environment } from '../../environments/environment';
import { Booking, CreateBookingRequest } from '../models/booking.model';
import { extractApiErrorMessage } from '../utils/http-error.util';

@Injectable({
  providedIn: 'root'
})
export class BookingService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/bookings`;

  createBooking(request: CreateBookingRequest): Observable<Booking> {
    return this.http.post<Booking>(this.baseUrl, request).pipe(
      catchError((err) => throwError(() => new Error(extractApiErrorMessage(err))))
    );
  }

  cancelBooking(bookingId: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${bookingId}`).pipe(
      catchError((err) => throwError(() => new Error(extractApiErrorMessage(err))))
    );
  }
}
