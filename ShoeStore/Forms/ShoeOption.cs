using ShoeStore.Models;

namespace ShoeStore.Forms;

internal sealed record ShoeOption(int Id, string Title, decimal Price)
{
    public static ShoeOption All { get; } = new(0, "Вся обувь", 0m);

    public static ShoeOption From(Shoe shoe)
    {
        return new ShoeOption(shoe.Id, $"№{shoe.Id} {shoe.Name}", shoe.Price);
    }

    public static List<ShoeOption> CreateList(IEnumerable<Shoe> shoes)
    {
        var options = new List<ShoeOption> { All };
        options.AddRange(shoes.Select(From));
        return options;
    }
}
