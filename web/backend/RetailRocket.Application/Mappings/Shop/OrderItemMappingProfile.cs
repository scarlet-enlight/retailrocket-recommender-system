using AutoMapper;
using RetailRocket.Application.DTOs.Response.Shop.OrderItems;
using RetailRocket.Domain.Entities.Shop;

namespace RetailRocket.Application.Mappings.Shop;

public class OrderItemMappingProfile : Profile
{
    public OrderItemMappingProfile()
    {
        SourceMemberNamingConvention = new LowerUnderscoreNamingConvention();
        DestinationMemberNamingConvention = new PascalCaseNamingConvention();
    
        CreateMap<OrderItem, OrderItemResponseDto>();
    }
}