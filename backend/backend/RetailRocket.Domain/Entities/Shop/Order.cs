namespace RetailRocket.Domain.Entities.Shop;

public class Order
{
    private readonly List<OrderItem> _items = new();

    public Guid order_id { get; } = Guid.NewGuid();
    public Guid user_id { get; private set; }
    public User? user { get; set; }
    public DateTime created_at { get; set; }
    public decimal total { get; private set; }
    public IReadOnlyCollection<OrderItem> items => _items;

    public Order(Guid user_id, decimal total)
    {
        this.user_id = user_id;
        this.total = total;
    }

    public void AddItem(Guid product_id, int quantity, decimal price)
    {
        _items.Add(new OrderItem(order_id, product_id, quantity, price));
        total = _items.Sum(i => i.price * i.quantity);
    }
}