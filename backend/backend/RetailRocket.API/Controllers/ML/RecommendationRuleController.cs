using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RetailRocket.Application.DTOs.Request.ML;
using RetailRocket.Application.DTOs.Response.ML;
using RetailRocket.Application.Services.ML;
using RetailRocket.Domain.Entities.ML;
using RetailRocket.Domain.Exceptions;

namespace RetailRocket.API.Controllers.ML;

[ApiController]
[Route("api/[controller]")]
public class RecommendationRuleController : ControllerBase
{
    private readonly RecommendationRuleService _recommendationRuleService;
    private readonly IMapper _mapper;

    private const double Epsilon = 1e-10;
    private static bool IsProvided(double value) => Math.Abs(value) > Epsilon;
    private static bool HasChanged(double newVal, double oldVal) => Math.Abs(newVal - oldVal) > Epsilon;

    public RecommendationRuleController(RecommendationRuleService recommendationRuleService, IMapper mapper)
    {
        _recommendationRuleService = recommendationRuleService;
        _mapper = mapper;
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var recommendationRules = await _recommendationRuleService.GetAllRecommendationRulesAsync();
        var result = _mapper.Map<IEnumerable<RecommendationRuleResponseDto>>(recommendationRules);
        return Ok(result);
    }

    [Authorize]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        if (id == Guid.Empty)
            throw new ValidationException("Recommendation Rule ID is required.");
        
        var recommendationRule = await _recommendationRuleService.GetRecommendationRuleAsync(id);
        if (recommendationRule is null)
            throw new NotFoundException("Recommendation rule not found.");
        return Ok(_mapper.Map<RecommendationRuleResponseDto>(recommendationRule));
    }
    
    [Authorize]
    [HttpGet("required-item/{reqItemId}")]
    public async Task<IActionResult> GetByRequiredItem(int reqItemId)
    {
        if (reqItemId < 1)
            throw new ValidationException("Target Item ID must be greater than 0.");
        
        // necessary service to find if such id exists
        
        var recommendationRules = await _recommendationRuleService.GetRecommendationRulesByRequiredItemAsync(reqItemId);
        if (recommendationRules is null)
            throw new NotFoundException("No recommendation rules were found for this required item.");
        return Ok(_mapper.Map<IEnumerable<RecommendationRuleResponseDto>>(recommendationRules));
    }
    
    [Authorize]
    [HttpGet("result-item/{resItemId}")]
    public async Task<IActionResult> GetByResultItem(int resItemId)
    {
        if (resItemId < 1)
            throw new ValidationException("Target Item ID must be greater than 0.");
        
        // necessary service to find if such id exists
        
        var recommendationRules = await _recommendationRuleService.GetRecommendationRulesByResultItemAsync(resItemId);
        if (recommendationRules is null)
            throw new NotFoundException("No recommendation rules were found for this target item.");
        return Ok(_mapper.Map<IEnumerable<RecommendationRuleResponseDto>>(recommendationRules));
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] RecommendationRuleCreateRequestDto dto)
    {
        if (dto.IfItemId < 1 || dto.ThenItemId < 1)
            throw new ValidationException("Recommendation Rule Items must be greater than 0.");

        if (!IsProvided(dto.Support) || !IsProvided(dto.Confidence) || !IsProvided(dto.Lift))
            throw new ValidationException("Support, Confidence and Lift values are required.");
        
        if (dto.Support < 0 || dto.Support > 1) 
            throw new ValidationException("Recommendation Rule's Support value must be between 0 and 1.");
        
        if (dto.Confidence < 0 || dto.Confidence > 1)
            throw new ValidationException("Recommendation Rule's Confidence value must be between 0 and 1.");
        
        if (dto.Lift < 0)
            throw new ValidationException("Recommendation Rule's Lift value must be greater than 0.");
        
        var recommendationRule = new RecommendationRule(
            dto.IfItemId,
            dto.ThenItemId,
            dto.Support,
            dto.Confidence,
            dto.Lift
            );
        await _recommendationRuleService.AddRecommendationRuleAsync(recommendationRule);

        var created =
            await _recommendationRuleService.GetRecommendationRuleAsync(recommendationRule.rule_id);
        return CreatedAtAction(nameof(GetById), new { id = created!.rule_id },
            _mapper.Map<RecommendationRuleResponseDto>(created)); 
    }
    
    [Authorize]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] RecommendationRuleRequestDto dto)
    {
        if (id == Guid.Empty)
            throw new ValidationException("Recommendation Rule ID is required.");
        
        var recommendationRule = await _recommendationRuleService.GetRecommendationRuleAsync(id);
        if (recommendationRule is null)
            throw new NotFoundException("Recommendation Rule not found.");

        if (dto.IfItemId < 1)
            throw new ValidationException("Required Item's ID must be greater than 0.");
        if (dto.ThenItemId < 1)
            throw new ValidationException("Target Item's ID must be greater than 0.");
        
        recommendationRule.UpdateRequiredItem(dto.IfItemId);
        recommendationRule.UpdateTargetItem(dto.ThenItemId);

        if (IsProvided(dto.Support))
        {
            if (dto.Support < 0 || dto.Support > 1)
                throw new ValidationException("Support must be between 0 and 1.");
            if (HasChanged(dto.Support, recommendationRule.support))
                recommendationRule.UpdateSupportValue(dto.Support);
        }

        if (IsProvided(dto.Confidence))
        {
            if (dto.Confidence < 0 || dto.Confidence > 1)
                throw new ValidationException("Confidence must be between 0 and 1.");
            if (HasChanged(dto.Confidence, recommendationRule.confidence))
                recommendationRule.UpdateConfidenceValue(dto.Confidence);
        }

        if (IsProvided(dto.Lift))
        {
            if (dto.Lift < 0)
                throw new ValidationException("Lift must be greater than 0.");
            if (HasChanged(dto.Lift, recommendationRule.lift))
                recommendationRule.UpdateLiftValue(dto.Lift);
        }
        
        await _recommendationRuleService.UpdateRecommendationRuleAsync(recommendationRule);
        return NoContent();
    }
    
    [Authorize]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (id == Guid.Empty)
            throw new ValidationException("Recommendation Rule ID is required.");
        
        var recommendationRule = await _recommendationRuleService.GetRecommendationRuleAsync(id);
        if (recommendationRule is null) 
            throw new NotFoundException("Recommendation Rule not found.");
        await _recommendationRuleService.DeleteRecommendationRuleAsync(id);
        return NoContent();
    }
}