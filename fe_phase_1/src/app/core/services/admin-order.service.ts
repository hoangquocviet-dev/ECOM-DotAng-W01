import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';
import { environment } from '../../../environments/environment';

export interface OrderItem {
  id: number;
  productName: string;
  image: string;
  price: number;
  quantity: number;
  total: number;
}

export interface Order {
  id: number;
  orderCode: string;
  customerName: string;
  customerEmail: string;
  customerPhone: string;
  shippingAddress: string;
  orderDate: Date;
  totalAmount: number;
  paymentStatus: 'Paid' | 'Unpaid' | 'Pending' | 'Failed';
  paymentMethod: 'COD' | 'MoMo' | 'MOMO';
  orderStatus: 'Pending' | 'Processing' | 'Shipping' | 'Completed' | 'Cancelled';
  items?: OrderItem[];
}

interface BackendOrderDetailDto {
  id: number;
  productId: number;
  productName: string;
  imageUrl?: string;
  quantity: number;
  unitPrice: number;
  total?: number;
}

interface BackendOrderDto {
  id: number;
  orderCode?: string;
  userId: number;
  customerName?: string;
  customerEmail?: string;
  customerPhone?: string;
  orderDate: string;
  totalAmount: number;
  status: string;
  shippingAddress: string;
  paymentMethod: string;
  paymentStatus: string;
  orderDetails?: BackendOrderDetailDto[];
}

@Injectable({ providedIn: 'root' })
export class AdminOrderService {
  private http = inject(HttpClient);
  private apiUrl = `${environment.apiUrl}/Orders`;

  getOrders(): Observable<Order[]> {
    return this.http.get<BackendOrderDto[]>(this.apiUrl).pipe(
      map(list => list.map(dto => this.mapOrder(dto)))
    );
  }

  getOrderDetails(id: number): Observable<Order> {
    return this.http.get<BackendOrderDto>(`${this.apiUrl}/${id}`).pipe(
      map(dto => this.mapOrder(dto))
    );
  }

  updateOrderStatus(id: number, status: string): Observable<Order> {
    return this.http.put<BackendOrderDto>(`${this.apiUrl}/${id}/status`, { status }).pipe(
      map(dto => this.mapOrder(dto))
    );
  }

  exportInvoicePdf(id: number): Observable<Blob> {
    return this.http.get(`${this.apiUrl}/${id}/invoice`, { responseType: 'blob' });
  }

  private mapOrder(dto: BackendOrderDto): Order {
    return {
      id: dto.id,
      orderCode: dto.orderCode || `ORD-${String(dto.id).padStart(5, '0')}`,
      customerName: dto.customerName || `User #${dto.userId}`,
      customerEmail: dto.customerEmail || '',
      customerPhone: dto.customerPhone || '',
      shippingAddress: dto.shippingAddress || '',
      orderDate: new Date(dto.orderDate),
      totalAmount: dto.totalAmount,
      paymentStatus: (dto.paymentStatus as Order['paymentStatus']) || 'Pending',
      paymentMethod: (dto.paymentMethod as Order['paymentMethod']) || 'COD',
      orderStatus: (dto.status as Order['orderStatus']) || 'Pending',
      items: (dto.orderDetails || []).map(d => ({
        id: d.id,
        productName: d.productName || `Product #${d.productId}`,
        image: d.imageUrl || 'https://placehold.co/50x50',
        price: d.unitPrice,
        quantity: d.quantity,
        total: d.total ?? d.unitPrice * d.quantity
      }))
    };
  }
}
