namespace RetailRocket.Application.DTOs.Short.Shop;

public record ProductShortDto()
{
    public Guid ProductId { get; set; }
    public string? Name { get; set; }
    public decimal? Price { get; set;  }
    public string ImageUrl { get; set; }
}