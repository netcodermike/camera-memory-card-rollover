using System.Text.Json;

try
{
    if (args.Length != 1)
        throw new ArgumentException("Pass one path to a JSON input file, such as sample.json.");
    string path = Path.GetFullPath(args[0]);
    using var data = JsonDocument.Parse(File.ReadAllText(path));
    CheckFields(data.RootElement);
    Console.WriteLine(JsonSerializer.Serialize(
        Analyze(data.RootElement),
        new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    return 0;
}
catch (Exception error) when (error is IOException or JsonException or FormatException
                               or ArgumentException or InvalidOperationException
                               or KeyNotFoundException or ArithmeticException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}

static string RequiredText(JsonElement item, string property)
{
    string? value = item.GetProperty(property).GetString();
    if (string.IsNullOrWhiteSpace(value))
        throw new ArgumentException($"{property} needs a value.");
    return value;
}

static void CheckFields(JsonElement node)
{
    if (node.ValueKind == JsonValueKind.Array)
    {
        foreach (var item in node.EnumerateArray()) CheckFields(item);
    }
    else if (node.ValueKind == JsonValueKind.Object)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in node.EnumerateObject())
        {
            if (!keys.Add(field.Name)) throw new ArgumentException($"Duplicate field: {field.Name}");
            CheckFields(field.Value);
        }
    }
}

static object Analyze(JsonElement input)
{
    var names = new HashSet<string>(StringComparer.Ordinal);
    var cards = new List<Card>();
    foreach (var row in input.GetProperty("cards").EnumerateArray())
    {
        string id = RequiredText(row, "id");
        long capacity = row.GetProperty("capacityBytes").GetInt64();
        long reserve = row.GetProperty("reserveBytes").GetInt64();
        if (!names.Add(id) || capacity <= 0 || reserve < 0 || reserve > capacity)
            throw new ArgumentException("Card IDs must be unique and the reserve cannot exceed positive capacity.");
        cards.Add(new Card(id, capacity, reserve));
    }
    if (cards.Count == 0)
        throw new ArgumentException("List at least one memory card.");

    names.Clear();
    var rejected = new List<object>();
    var rollovers = new List<object>();
    var assignments = new List<object>();
    int current = 0;
    long maximum = cards.Max(card => card.UsableBytes);
    foreach (var row in input.GetProperty("shots").EnumerateArray())
    {
        string id = RequiredText(row, "id");
        long bytes = row.GetProperty("bytes").GetInt64();
        if (!names.Add(id) || bytes <= 0)
            throw new ArgumentException("Shot IDs must be unique and each shot must use positive bytes.");

        int target = cards.FindIndex(current, card => card.HeadroomBytes >= bytes);
        if (target < 0)
        {
            rejected.Add(new { Shot = id, Bytes = bytes, Reason = bytes > maximum ? "over-capacity" : "insufficient-remaining" });
            continue;
        }
        if (target > current)
        {
            rollovers.Add(new
            {
                BeforeShot = id, From = cards[current].Id, To = cards[target].Id,
                SkippedCards = cards.Skip(current + 1).Take(target - current - 1).Select(card => card.Id).ToArray()
            });
            current = target;
        }
        Card card = cards[current];
        card.UsedBytes += bytes;
        card.ShotCount++;
        assignments.Add(new { Shot = id, Bytes = bytes, Card = card.Id });
    }
    return new
    {
        StrandedBytes = cards.Take(current).Sum(card => (decimal)card.HeadroomBytes),
        Assigned = assignments.Count, RejectedCount = rejected.Count,
        Rollovers = rollovers, Rejected = rejected, Cards = cards, Assignments = assignments
    };
}

sealed class Card(string id, long capacity, long reserve)
{
    public string Id { get; } = id;
    public long CapacityBytes { get; } = capacity;
    public long ReserveBytes { get; } = reserve;
    public long UsableBytes => CapacityBytes - ReserveBytes;
    public long UsedBytes { get; set; }
    public long HeadroomBytes => UsableBytes - UsedBytes;
    public int ShotCount { get; set; }
}
