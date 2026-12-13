import { Routes } from '@angular/router';
import { RoomsListComponent } from './components/rooms-list/rooms-list.component';
import { RoomScheduleComponent } from './components/room-schedule/room-schedule.component';
import { FindAvailableRoomsComponent } from './components/find-available-rooms/find-available-rooms.component';

export const routes: Routes = [
  { path: '', redirectTo: 'rooms', pathMatch: 'full' },
  { path: 'rooms', component: RoomsListComponent },
  { path: 'rooms/:id', component: RoomScheduleComponent },
  { path: 'available', component: FindAvailableRoomsComponent },
  { path: '**', redirectTo: 'rooms' }
];
