using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace RetailRocket.Application.Settings.RateLimiter;

public class RateLimiterSettings
{
    public const string SectionName = "RateLimiter";

    [Required, ValidateObjectMembers] public GlobalSettings Global { get; set; } = new();
    [Required, ValidateObjectMembers] public SlidingWindowSettings Login { get; set; } = new();
    [Required, ValidateObjectMembers] public WindowSettings Register { get; set; } = new();
    [Required, ValidateObjectMembers] public WindowSettings Mail { get; set; } = new();
    [Required, ValidateObjectMembers] public WindowSettings Default { get; set; } = new();
}

public class GlobalSettings
{
    [Range(1, 100000)] public int TokenLimit { get; set; }
    [Range(1, 100000)] public int TokensPerPeriod { get; set; }
    [Range(1, 3600)]   public int RegenTimeMinutes { get; set; }
    [Range(0, 1000)]   public int QueueLimit { get; set; }
    public bool AutoRegen { get; set; } = true;
}


public class SlidingWindowSettings
{
    [Range(1, 100)] public int Limit { get; set; }
    [Range(1, 60)] public int WindowTimeMinutes { get; set; }
    [Range(1, 100)] public int SegmentPerWindow { get; set; }
    [Range(0, 1000)] public int QueueLimit { get; set; }
}

public class WindowSettings
{
    [Range(1, 100)] public int Limit { get; set; }
    [Range(1, 60)] public int WindowTimeMinutes { get; set; }
    [Range(0, 1000)] public int QueueLimit { get; set; }
}