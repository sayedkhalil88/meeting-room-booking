import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, catchError, throwError } from 'rxjs';
import { environment } from '../../environments/environment';
import { Room } from '../models/room.model';
import { Booking } from '../models/booking.model';
import { extractApiErrorMessage } from '../utils/http-error.util';

@Injectable({
  providedIn: 'root'
})
export class RoomService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/rooms`;

  getRooms(): Observable<Room[]> {
    return this.http.get<Room[]>(this.baseUrl).pipe(
      catchError((err) => throwError(() => new Error(extractApiErrorMessage(err))))
    );
  }

  getRoomBookings(roomId: number, date: string): Observable<Booking[]> {
    const params = new HttpParams().set('date', date);
    return this.http.get<Booking[]>(`${this.baseUrl}/${roomId}/bookings`, { params }).pipe(
      catchError((err) => throwError(() => new Error(extractApiErrorMessage(err))))
    );
  }

  getAvailableRooms(startTime: string, endTime: string, minCapacity = 1): Observable<Room[]> {
    const params = new HttpParams()
      .set('startTime', startTime)
      .set('endTime', endTime)
      .set('minCapacity', String(minCapacity));

    return this.http.get<Room[]>(`${this.baseUrl}/available`, { params }).pipe(
      catchError((err) => throwError(() => new Error(extractApiErrorMessage(err))))
    );
  }
}
