using AutoMapper;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using RetailRocket.Application.DTOs.Request.Shop.Carts;
using RetailRocket.Application.DTOs.Response.Shop.Carts;
using RetailRocket.Application.DTOs.Response.Shop.Products;
using RetailRocket.Application.Services.Recommendation;
using RetailRocket.Application.Services.Shop;
using RetailRocket.Domain.Entities.Shop;
using RetailRocket.Domain.Exceptions;

namespace RetailRocket.API.Controllers.Shop;

[ApiController]
[Route("api/[controller]")]
public class CartController : ControllerBase
{
    private readonly CartService _cartService;
    private readonly UserService _userService;
    private readonly ProductService _productService;
    private readonly ProductRecommendationService _recommendationService;
    private readonly IMapper _mapper;

    public CartController(CartService cartService, UserService userService, ProductService productService, ProductRecommendationService recommendationService, IMapper mapper)
    {
        _cartService = cartService;
        _userService = userService;
        _productService = productService;
        _recommendationService = recommendationService;
        _mapper = mapper;
    }

    [Authorize]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        if (id == Guid.Empty)
            throw new ValidationException("Cart ID is required.");
        
        var cart = await _cartService.GetCartAsync(id);
        if (cart is null)
            throw new NotFoundException("Cart not found.");
        return Ok(_mapper.Map<CartResponseDto>(cart));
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
        
        var carts = await _cartService.GetCartsByUserAsync(userId);
        if (carts is null)
            throw new NotFoundException("User does not have any carts.");
        
        return Ok(_mapper.Map<IEnumerable<CartResponseDto>>(carts));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetMine()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userIdClaim is null)
            throw new AuthenticationException("You must be logged in to view your carts.");
        var userId = Guid.Parse(userIdClaim);

        var carts = await _cartService.GetCartsByUserAsync(userId);
        return Ok(_mapper.Map<IEnumerable<CartResponseDto>>(carts));
    }
    
    [Authorize]
    [HttpGet("me/recommendations")]
    public async Task<IActionResult> GetMyRecommendations()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var products = await _recommendationService.GetForCartAsync(userId, 1, take: 5);
        return Ok(_mapper.Map<IEnumerable<ProductResponseDto>>(products));
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CartCreateRequestDto dto)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userIdClaim is null)
            throw new AuthenticationException("You must be logged in to add new carts.");
        var userId = Guid.Parse(userIdClaim);
        
        if (dto.ProductId == Guid.Empty)
            throw new ValidationException("A selected product is required.");
        if (dto.Quantity < 1)
            throw new ValidationException("Quantity of this product must be greater than 0.");

        var product = await _productService.GetProductAsync(dto.ProductId)
            ?? throw new NotFoundException("Product not found.");
        if (!product.item.available)
            throw new ValidationException($"{product.name} is currently available.");
        
        var existing = (await _cartService.GetCartsByUserAsync(userId))
            .FirstOrDefault(c => c.product_id == dto.ProductId);

        if (existing is not null)
        {
            existing.UpdateQuantity(existing.quantity + dto.Quantity);
            await _cartService.UpdateCartAsync(existing);
            return Ok(_mapper.Map<CartResponseDto>(await _cartService.GetCartAsync(existing.cart_id)));
        }
        
        var cart = new Cart(userId, dto.ProductId, dto.Quantity);
        await _cartService.AddCartAsync(cart);
        var created = await _cartService.GetCartAsync(cart.cart_id);
        return CreatedAtAction(nameof(GetById), new { id = cart.cart_id },
            _mapper.Map<CartResponseDto>(created));
    }

    [Authorize]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] CartUpdateRequestDto dto)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userIdClaim is null)
            throw new AuthenticationException("You must be logged in to add new carts.");
        var userId = Guid.Parse(userIdClaim);
        
        var cart = await _cartService.GetCartAsync(id);
        if (cart is null || cart.user_id != userId) 
            throw new NotFoundException("Cart not found.");
        
        if (dto.ProductId != cart.product_id)
            throw new ValidationException("The product of a cart item can't be changed. Remove it and add another.");
        
        var product = await _productService.GetProductAsync(dto.ProductId);
        if (product is null)
            throw new NotFoundException("Product not found.");

        cart.UpdateProduct(dto.ProductId);
        
        if (dto.Quantity < 1)
            throw new ValidationException("Quantity of this product must be greater than 0.");
        cart.UpdateQuantity(dto.Quantity);
        
        await _cartService.UpdateCartAsync(cart);
        return NoContent();
    }

    [Authorize]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userIdClaim is null)
            throw new AuthenticationException("You must be logged in to add new carts.");
        var userId = Guid.Parse(userIdClaim);
        
        if (id == Guid.Empty)
            throw new ValidationException("Cart ID is required.");
        
        var cart = await _cartService.GetCartAsync(id);
        if (cart is null || cart.user_id != userId)
            throw new NotFoundException("Cart not found.");
        await _cartService.DeleteCartAsync(id);
        return NoContent();
    }
}