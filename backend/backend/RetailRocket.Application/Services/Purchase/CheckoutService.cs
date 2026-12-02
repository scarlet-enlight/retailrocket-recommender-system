using RetailRocket.Application.Interfaces.Shop;
using RetailRocket.Application.Services.Shop;
using RetailRocket.Domain.Entities.Shop;
using RetailRocket.Domain.Exceptions;

namespace RetailRocket.Application.Services.Purchase;

public class CheckoutService
{
    private readonly CartService _cartService;
    private readonly ProductService _productService;
    private readonly IOrderRepository _orderRepository;

    public CheckoutService(CartService cartService, ProductService productService, IOrderRepository orderRepository)
    {
        _cartService = cartService;
        _productService = productService;
        _orderRepository = orderRepository;
    }

    public async Task<Order> CheckoutAsync(Guid userId)
    {
        var cartRows = (await _cartService.GetCartsByUserAsync(userId)).ToList();
        if (cartRows.Count == 0)
            throw new ValidationException("Your cart is empty.");

        var order = new Order(userId, 0);
        foreach (var row in cartRows)
        {
            var product = await _productService.GetProductAsync(row.product_id)
                          ?? throw new NotFoundException("A product in your cart no longer exists.");
            if (!product.item.available)
                throw new ValidationException($"{product.name} is currently unavailable.");
            if (product.price is null or <= 0)
                throw new ValidationException($"{product.name} has no valid price.");
            
            order.AddItem(product.product_id, row.quantity, product.price.Value);
        }
        
        await _orderRepository.AddWithItemsAsync(order, cartRows);
        return order;
    }
}
