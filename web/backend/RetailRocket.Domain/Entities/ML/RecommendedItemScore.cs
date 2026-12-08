namespace RetailRocket.Domain.Entities.ML;

public class RecommendedItemScore
{
    public int ItemId { get; set; }
    public double Lift { get; set; }
    public int Sources { get; set; }
    
    public RecommendedItemScore(int ItemId, double Lift, int Scores)
    {
        this.ItemId = ItemId;
        this.Lift = Lift;
        this.Sources = Scores;
    }
}