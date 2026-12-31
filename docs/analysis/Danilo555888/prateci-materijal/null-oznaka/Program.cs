using System.Text.Json;
using Exploration.Domain.LocationSearchRecords;
using Exploration.Domain.Tours;
var tags = JsonSerializer.Deserialize<P>("{\"tags\":[null]}", new JsonSerializerOptions(JsonSerializerDefaults.Web))!.Tags;
Console.WriteLine($"JSON prihvacen, broj oznaka: {tags!.Count}, prva je null: {tags[0] is null}");
var now = DateTime.UtcNow; var day = DateOnly.FromDateTime(now);
var center = new Location(45.25, 19.85);
LocationSearchRecord Search(List<string>? t) => new(Guid.NewGuid(), center, 5, new LocationSearchCriteria(null, null, t, null, null, null, null, null), 1, now);
void Run(string name, List<LocationSearchRecord> s) { try { new SearchZoneAnalytics().Analyze(s, new SearchArea(45, 19, 46, 20), new SearchPeriod(day, day), []); Console.WriteLine($"{name}: radi"); } catch (Exception e) { Console.WriteLine($"{name}: PADA {e.GetType().Name}"); } }
Run("Samo ispravne pretrage", [Search(["muzej"]), Search(null)]);
Run("Dodata jedna pretraga sa null oznakom", [Search(["muzej"]), Search(tags)]);
record P(List<string>? Tags);
