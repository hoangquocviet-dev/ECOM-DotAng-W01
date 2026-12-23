import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule, Router } from '@angular/router';
import { HttpClient } from '@angular/common/http';
import { CartService } from '../../services/cart.service';
import { ICartItem } from '../../../../models/cart.model';
import { environment } from '../../../../../environments/environment';

interface CheckoutResponse {
  order?: { id: number; orderCode?: string; totalAmount?: number };
  paymentUrl?: string;
}

@Component({
  selector: 'app-checkout-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule],
  templateUrl: './checkout-page.component.html',
  styleUrl: './checkout-page.component.scss'
})
export class CheckoutPageComponent implements OnInit {
  private http = inject(HttpClient);
  private cartService = inject(CartService);
  private router = inject(Router);

  cartItems: ICartItem[] = [];
  shippingFee: number = 30000;
  paymentMethod: 'COD' | 'MoMo' = 'COD';

  fullName: string = '';
  email: string = '';
  phone: string = '';
  shippingAddress: string = '';
  note: string = '';
  voucherCode: string = '';

  isSubmitting: boolean = false;
  errorMessage: string = '';

  ngOnInit(): void {
    this.cartItems = this.cartService.getItems();
    if (this.cartItems.length === 0) {
      this.router.navigate(['/cart']);
    }
  }

  getSubtotal(): number {
    return this.cartService.getTotal();
  }

  getTotal(): number {
    return this.getSubtotal() + this.shippingFee;
  }

  setPaymentMethod(method: 'COD' | 'MoMo') {
    this.paymentMethod = method;
  }

  placeOrder() {
    this.errorMessage = '';
    const trimmedAddress = this.shippingAddress.trim();
    if (!trimmedAddress) {
      this.errorMessage = 'Vui lòng nhập địa chỉ nhận hàng trước khi đặt hàng.';
      return;
    }

    this.isSubmitting = true;
    const payload = {
      shippingAddress: trimmedAddress,
      paymentMethod: this.paymentMethod,
      voucherCode: this.voucherCode.trim() || null
    };

    this.http
      .post<CheckoutResponse>(`${environment.apiUrl}/Orders/checkout`, payload)
      .subscribe({
        next: res => {
          this.isSubmitting = false;
          this.cartService.clearCart();
          if (res?.paymentUrl) {
            window.location.href = res.paymentUrl;
            return;
          }
          this.router.navigate(['/order-success'], {
            queryParams: res?.order?.id ? { orderId: res.order.id } : undefined
          });
        },
        error: err => {
          this.isSubmitting = false;
          this.errorMessage =
            err?.error?.detail ||
            (typeof err?.error === 'string' ? err.error : '') ||
            'Đặt hàng thất bại. Vui lòng kiểm tra tồn kho hoặc mã giảm giá và thử lại.';
        }
      });
  }
}
