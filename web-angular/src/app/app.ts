import { Component } from '@angular/core';

import { RegistrationForm } from './registration/registration-form';

@Component({
  imports: [RegistrationForm],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {}
