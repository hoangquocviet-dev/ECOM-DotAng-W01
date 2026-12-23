import { Routes } from '@angular/router';
import { adminGuard, authGuard } from './core/guards/auth.guard';

export const routes: Routes = [
  {
    path: 'auth',
    loadChildren: () => import('./features/auth/auth.routes').then(m => m.AUTH_ROUTES)
  },
  {
    path: 'admin',
    canActivate: [adminGuard],
    loadChildren: () => import('./features/admin/admin.routes').then(m => m.ADMIN_ROUTES)
  },
  {
    path: '',
    loadComponent: () => import('./layouts/main-layout/main-layout.component').then(m => m.MainLayoutComponent),
    children: [
      {
        path: 'products',
        loadComponent: () => import('./features/products/components/product-list/product-list').then(m => m.ProductList)
      },
      {
        path: 'product/:slug',
        loadComponent: () => import('./features/products/components/product-detail/product-detail.component').then(m => m.ProductDetailComponent)
      },
      {
        path: 'cart',
        loadComponent: () => import('./features/checkout/components/cart/cart.component').then(m => m.CartComponent)
      },
      {
        path: 'checkout',
        canActivate: [authGuard],
        loadComponent: () => import('./features/checkout/components/checkout-page/checkout-page.component').then(m => m.CheckoutPageComponent)
      },
      {
        path: 'order-success',
        loadComponent: () => import('./features/checkout/components/order-success/order-success.component').then(m => m.OrderSuccessComponent)
      },
      {
        path: 'order-failed',
        loadComponent: () => import('./features/checkout/components/order-failed/order-failed.component').then(m => m.OrderFailedComponent)
      },
      {
        path: 'profile',
        canActivate: [authGuard],
        loadChildren: () => import('./features/user-profile/user-profile.routes').then(m => m.USER_PROFILE_ROUTES)
      },
      {
        path: '',
        loadChildren: () => import('./features/cms/cms.routes').then(m => m.CMS_ROUTES)
      },
      {
        path: '',
        loadComponent: () => import('./features/home/home.component').then(m => m.HomeComponent)
      }
    ]
  }
];
