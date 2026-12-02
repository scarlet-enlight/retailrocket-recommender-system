using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using RetailRocket.Application.DTOs.Response.Shop.Orders;
using RetailRocket.Application.Services.Purchase;
using RetailRocket.Application.Services.Shop;
using RetailRocket.Domain.Exceptions;

namespace RetailRocket.API.Controllers.Shop;

[ApiController]
[Route("api/[controller]")]
public class OrderController : ControllerBase
{
    private readonly OrderService _orderService;
    private readonly UserService _userService;
    private readonly CheckoutService _checkoutService;
    private readonly IMapper _mapper;

    public OrderController(OrderService orderService, UserService userService, CheckoutService checkoutService, IMapper mapper)
    {
        _orderService = orderService;
        _userService = userService;
        _checkoutService = checkoutService;
        _mapper = mapper;
    }
    
    [Authorize]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        if (id == Guid.Empty)
            throw new ValidationException("Order ID is required.");
        
        var order = await _orderService.GetOrderAsync(id);
        if (order is null) 
            throw new NotFoundException("Order not found.");
        return Ok(_mapper.Map<OrderResponseDto>(order));
    }
    
    [Authorize]
    [HttpGet("user/{userId}")]
    public async Task<IActionResult> GetAllByUser(Guid userId)
    {
        if (userId == Guid.Empty)
            throw new ValidationException("User ID is required.");
        
        var user = await _userService.GetUserAsync(userId);
        if (user is null)
            throw new NotFoundException("User not found.");
        
        var orders = await _orderService.GetOrdersByUserAsync(userId);
        if (orders is null)
            throw new NotFoundException("User does not have any orders.");
        return Ok(_mapper.Map<IEnumerable<OrderResponseDto>>(orders));
    }
    
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create() // add transaction system
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!
            ?? throw new AuthenticationException("You must be logged in."));
        var user = await _userService.GetUserAsync(userId);
        if (user is null)
            throw new NotFoundException("User not found.");

        var order = await _checkoutService.CheckoutAsync(userId);
        var created = await _orderService.GetOrderAsync(order.order_id);
        return CreatedAtAction(nameof(GetById), new { id = created!.order_id },
            _mapper.Map<OrderResponseDto>(created));
    }

    [Authorize] // add perhaps and admin control over this endpoint?
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)! 
                                ?? throw new AuthenticationException("You must be logged in."));
        var user = await _userService.GetUserAsync(userId);
        if (user is null)
            throw new NotFoundException("User not found.");
        
        if (id == Guid.Empty)
            throw new ValidationException("Order ID is required.");
        
        var order = await _orderService.GetOrderAsync(id);
        if (order is null)
            throw new NotFoundException("Order not found.");
        await _orderService.DeleteOrderAsync(id);
        return NoContent();
    }
}