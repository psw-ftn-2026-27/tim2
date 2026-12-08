import { httpResource } from '@angular/common/http';
import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DiscountedTourDto } from '../../api/payment-api-types';

@Component({
  imports: [RouterLink],
  selector: 'app-sales',
  styleUrl: './sales.scss',
  templateUrl: './sales.html',
})
export class Sales {
  // The server returns only the tours on discount today, with the biggest discount first.
  protected readonly tours = httpResource<DiscountedTourDto[]>(() => '/api/payment/discounts/active');
}
