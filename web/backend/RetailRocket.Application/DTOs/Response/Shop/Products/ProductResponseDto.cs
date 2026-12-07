using RetailRocket.Application.DTOs.Short.Historical;

namespace RetailRocket.Application.DTOs.Response.Shop.Products;

public record ProductResponseDto
{
    public Guid ProductId { get; set; }
    public string? Name { get; set; }
    public decimal? Price { get; set; }
    public CategoryShortDto? Category { get; set; }
    public bool IsAvailable { get; set; }
    public string ImageUrl { get; set; }
}