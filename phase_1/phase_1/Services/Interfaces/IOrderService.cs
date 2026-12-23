using phase_1.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace phase_1.Services.Interfaces
{
    public interface IOrderService
    {
        Task<Order?> CheckoutAsync(int userId, string shippingAddress, string paymentMethod, string? voucherCode = null);
        Task<IEnumerable<Order>> GetOrdersByUserIdAsync(int userId);
        Task<IEnumerable<Order>> GetAllOrdersAsync();
        Task<Order?> GetOrderByIdAsync(int orderId);
        Task<Order?> UpdateOrderStatusAsync(int orderId, string newStatus);
        Task<Order?> UpdatePaymentStatusAsync(int orderId, string paymentStatus);
        Task<byte[]> GenerateInvoicePdfAsync(int orderId);
    }
}
