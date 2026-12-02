using RetailRocket.Application.DTOs.Short.Shop;
using RetailRocket.Domain.Entities.Shop;

namespace RetailRocket.Application.DTOs.Response.Shop.OrderItems;

public record OrderItemResponseDto
{
    public ProductShortDto Product { get; set; }
    public int Quantity { get; set; }
    public decimal Price { get; set; }
}