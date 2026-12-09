using System.Text;
using ConsoleApplication.Models;
using GroveGames.Serialization;

namespace ConsoleApplication;

public static class Program
{
    public static void Main()
    {
        var json = new JsonSerializer();
        var messagePack = new MessagePackSerializer();
        var csv = new CsvSerializer();

        var save = new PlayerSave
        {
            Name = "Hero",
            Level = 12,
            Gold = 4_500,
            PlayTime = 3_600.5,
            Items = [new Item { Id = "sword", Count = 1, Weight = 3.5f }, new Item { Id = "potion", Count = 5, Weight = 0.2f }]
        };

        var jsonBytes = json.Serialize(save);
        Console.WriteLine($"JSON ({jsonBytes.Length} bytes): {Encoding.UTF8.GetString(jsonBytes)}");

        var messagePackBytes = messagePack.Serialize(save);
        Console.WriteLine($"MessagePack: {messagePackBytes.Length} bytes");

        var converted = new Converter(messagePack, json).Convert<PlayerSave>(messagePackBytes);
        Console.WriteLine($"MessagePack -> JSON matches: {converted.AsSpan().SequenceEqual(jsonBytes)}");

        Console.WriteLine($"CSV rows:\n{Encoding.UTF8.GetString(csv.Serialize(save.Items))}");

        var item = json.Serialize(new Item { Id = "shield", Count = 1 });
        Console.WriteLine($"Item: {Encoding.UTF8.GetString(item)}");

        var tree = json.Deserialize<DataValue>(Encoding.UTF8.GetBytes("{\"name\":\"Veteran\",\"coins\":90}"));
        tree.AsObject.Rename("coins", "gold");
        var renamed = json.Deserialize<PlayerSave>(json.Serialize(tree))!;
        Console.WriteLine($"Changed by field name through a DataValue: {renamed.Name}, gold {renamed.Gold}");
    }
}
