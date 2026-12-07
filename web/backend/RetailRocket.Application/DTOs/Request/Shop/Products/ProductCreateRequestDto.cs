namespace RetailRocket.Application.DTOs.Request.Shop.Products;

public record ProductCreateRequestDto
{
    public int ItemId { get; set; }
    public string? Name { get; set; }
    public decimal? Price { get; set; }
    public int CategoryId { get; set; }
    public string ImageUrl { get; set; }
}