using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using phase_1.Controllers;
using phase_1.Hubs;
using phase_1.Models;
using phase_1.Repositories;
using phase_1.Services;
using phase_1.Services.Interfaces;
using Xunit;

namespace phase_1.Tests;

public class OrderSecurityAndLogicTests
{
    private static (
        OrderService Service,
        Mock<IOrderRepository> OrderRepo,
        Mock<ICartRepository> CartRepo,
        Mock<IProductRepository> ProductRepo,
        Mock<IVoucherRepository> VoucherRepo,
        Mock<IUserRepository> UserRepo,
        Mock<IHubClients> HubClients,
        Mock<IClientProxy> AdminsProxy,
        Mock<IClientProxy> UserProxy,
        Mock<IClientProxy> AllProxy
    ) CreateOrderServiceSut()
    {
        var orderRepo = new Mock<IOrderRepository>();
        var cartRepo = new Mock<ICartRepository>();
        var productRepo = new Mock<IProductRepository>();
        var voucherRepo = new Mock<IVoucherRepository>();
        var userRepo = new Mock<IUserRepository>();
        var companyRepo = new Mock<ICompanySettingRepository>();

        var hubContext = new Mock<IHubContext<NotificationHub>>();
        var hubClients = new Mock<IHubClients>();
        var adminsProxy = new Mock<IClientProxy>();
        var userProxy = new Mock<IClientProxy>();
        var allProxy = new Mock<IClientProxy>();

        hubClients.Setup(c => c.Group(NotificationHub.AdminsGroup)).Returns(adminsProxy.Object);
        hubClients.Setup(c => c.User(It.IsAny<string>())).Returns(userProxy.Object);
        hubClients.Setup(c => c.All).Returns(allProxy.Object);
        hubContext.SetupGet(h => h.Clients).Returns(hubClients.Object);

        orderRepo.Setup(r => r.CreateOrderAsync(It.IsAny<Order>()))
            .ReturnsAsync((Order o) => { o.Id = 42; return o; });

        var service = new OrderService(
            orderRepo.Object,
            cartRepo.Object,
            productRepo.Object,
            voucherRepo.Object,
            userRepo.Object,
            hubContext.Object,
            companyRepo.Object,
            NullLogger<OrderService>.Instance,
            context: null);

        return (service, orderRepo, cartRepo, productRepo, voucherRepo, userRepo, hubClients, adminsProxy, userProxy, allProxy);
    }

    [Fact]
    public async Task CheckoutAsync_ThrowsAndDoesNotDeductStock_WhenInsufficientStock()
    {
        var sut = CreateOrderServiceSut();
        var product = new Product { Id = 1, Name = "Mechanical Keyboard", Price = 500_000, StockQuantity = 1, LowStockThreshold = 5 };
        sut.CartRepo.Setup(r => r.GetCartByUserIdAsync(10)).ReturnsAsync(new Cart
        {
            UserId = 10,
            CartItems = new List<CartItem> { new() { ProductId = 1, Quantity = 3 } }
        });
        sut.ProductRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(product);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.Service.CheckoutAsync(10, "123 Le Loi", "COD"));

        Assert.Equal(1, product.StockQuantity);
        sut.ProductRepo.Verify(r => r.UpdateAsync(It.IsAny<Product>()), Times.Never);
        sut.OrderRepo.Verify(r => r.CreateOrderAsync(It.IsAny<Order>()), Times.Never);
    }

    [Fact]
    public async Task CheckoutAsync_ValidatesVoucherBeforeDeductingStock()
    {
        var sut = CreateOrderServiceSut();
        var product = new Product { Id = 1, Name = "Gaming Mouse", Price = 300_000, StockQuantity = 10, LowStockThreshold = 5 };
        sut.CartRepo.Setup(r => r.GetCartByUserIdAsync(10)).ReturnsAsync(new Cart
        {
            UserId = 10,
            CartItems = new List<CartItem> { new() { ProductId = 1, Quantity = 2 } }
        });
        sut.ProductRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(product);
        sut.VoucherRepo.Setup(r => r.GetVoucherByCodeAsync("EXPIRED")).ReturnsAsync(new Voucher
        {
            Id = 5,
            Code = "EXPIRED",
            DiscountAmount = 50_000,
            ExpiryDate = DateTime.UtcNow.AddDays(-1),
            UsageLimit = 10,
            UsedCount = 0
        });

        await Assert.ThrowsAsync<ArgumentException>(() =>
            sut.Service.CheckoutAsync(10, "123 Le Loi", "COD", "EXPIRED"));

        Assert.Equal(10, product.StockQuantity);
        sut.ProductRepo.Verify(r => r.UpdateAsync(It.IsAny<Product>()), Times.Never);
        sut.OrderRepo.Verify(r => r.CreateOrderAsync(It.IsAny<Order>()), Times.Never);
    }

    [Fact]
    public async Task CheckoutAsync_SendsLowStockAlertOnlyToAdminsGroup_NeverToAll()
    {
        var sut = CreateOrderServiceSut();
        var product = new Product { Id = 7, Name = "USB-C Hub", Price = 200_000, StockQuantity = 4, LowStockThreshold = 5 };
        sut.CartRepo.Setup(r => r.GetCartByUserIdAsync(10)).ReturnsAsync(new Cart
        {
            UserId = 10,
            CartItems = new List<CartItem> { new() { ProductId = 7, Quantity = 2 } }
        });
        sut.ProductRepo.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(product);

        var order = await sut.Service.CheckoutAsync(10, "123 Le Loi", "COD");

        Assert.NotNull(order);
        Assert.Equal(2, product.StockQuantity);
        Assert.Equal(400_000, order!.TotalAmount);

        sut.AdminsProxy.Verify(
            p => p.SendCoreAsync("ReceiveLowStockAlert", It.Is<object?[]>(a => a.Length == 3 && (int)a[0]! == 7), default),
            Times.Once);
        sut.AllProxy.Verify(
            p => p.SendCoreAsync(It.IsAny<string>(), It.IsAny<object?[]>(), default),
            Times.Never);
    }

    [Fact]
    public async Task UpdateOrderStatusAsync_SendsStatusUpdateOnlyToOrderOwner_NeverToAll()
    {
        var sut = CreateOrderServiceSut();
        var order = new Order { Id = 99, UserId = 77, Status = "Pending", TotalAmount = 150_000 };
        sut.OrderRepo.Setup(r => r.GetOrderByIdAsync(99)).ReturnsAsync(order);

        var updated = await sut.Service.UpdateOrderStatusAsync(99, "Shipping");

        Assert.NotNull(updated);
        Assert.Equal("Shipping", updated!.Status);
        sut.HubClients.Verify(c => c.User("77"), Times.Once);
        sut.UserProxy.Verify(
            p => p.SendCoreAsync("ReceiveOrderStatusUpdate", It.Is<object?[]>(a => a.Length == 3 && (int)a[0]! == 99), default),
            Times.Once);
        sut.AllProxy.Verify(
            p => p.SendCoreAsync(It.IsAny<string>(), It.IsAny<object?[]>(), default),
            Times.Never);
    }

    [Fact]
    public async Task ExportInvoiceAsync_ReturnsForbid_WhenDifferentNonAdminUserRequestsOrder()
    {
        var orderService = new Mock<IOrderService>();
        var momoService = new Mock<IMomoService>();
        orderService.Setup(s => s.GetOrderByIdAsync(50)).ReturnsAsync(new Order { Id = 50, UserId = 100 });

        var controller = new OrdersController(orderService.Object, momoService.Object, NullLogger<OrdersController>.Instance);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, "200"),
                    new Claim(ClaimTypes.Role, "User")
                }, "TestAuth"))
            }
        };

        var result = await controller.ExportInvoiceAsync(50);

        Assert.IsType<ForbidResult>(result);
        orderService.Verify(s => s.GenerateInvoicePdfAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task ExportInvoiceAsync_AllowsOwnerAndAdmin()
    {
        var orderService = new Mock<IOrderService>();
        var momoService = new Mock<IMomoService>();
        orderService.Setup(s => s.GetOrderByIdAsync(50)).ReturnsAsync(new Order { Id = 50, UserId = 100 });
        orderService.Setup(s => s.GenerateInvoicePdfAsync(50)).ReturnsAsync(new byte[] { 1, 2, 3 });

        var controller = new OrdersController(orderService.Object, momoService.Object, NullLogger<OrdersController>.Instance);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, "999"),
                    new Claim(ClaimTypes.Role, "Admin")
                }, "TestAuth"))
            }
        };

        var adminResult = await controller.ExportInvoiceAsync(50);
        Assert.IsType<FileContentResult>(adminResult);
    }
}
