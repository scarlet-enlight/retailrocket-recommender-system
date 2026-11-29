namespace RetailRocket.Application.Settings.RateLimiter;

public class RateLimiterSettings
{
    public const string SectionName = "RateLimiter";

    public TokenBucketSettings Global { get; set; } = new();
    public SlidingWindowSettings Login { get; set; } = new();
    public FixedWindowSettings Register { get; set; } = new();
    public FixedWindowSettings Mail { get; set; } = new();
    public FixedWindowSettings Default { get; set; } = new();
}

public class TokenBucketSettings
{
    public int TokenLimit { get; set; }
    public int TokensPerPeriod { get; set; }
    public int RegenTimeMinutes { get; set; }
    public int QueueLimit { get; set; }
    public bool AutoRegen { get; set; }
}

public class SlidingWindowSettings
{
    public int Limit { get; set; }
    public int WindowTimeMinutes { get; set; }
    public int SegmentPerWindow { get; set; }
    public int QueueLimit { get; set; }
}

public class FixedWindowSettings
{
    public int Limit { get; set; }
    public int WindowTimeMinutes { get; set; }
    public int QueueLimit { get; set; }
}