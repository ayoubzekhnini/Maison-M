import { Route } from '@angular/router';
import ProductDetails from './product-details/product-details';
import ShopComponent from './shop';

export const shopRoutes: Route[] = [
  { path: '', component: ShopComponent },
  { path: ':id', component: ProductDetails },
];
