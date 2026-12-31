using System.Text.Json;
using Games.Domain.Quizzes;
// Iste podrazumevane opcije koje koriste ASP.NET Core kontroleri.
var web = new JsonSerializerOptions(JsonSerializerDefaults.Web);
void Try(string name, Func<object> f) { try { Console.WriteLine($"{name}: {f()}"); } catch (Exception e) { Console.WriteLine($"{name}: ODBIJENO {e.GetType().Name}: {e.Message}"); } }
Try("JSON NaN bez navodnika", () => JsonSerializer.Deserialize<P>("{\"latitude\":NaN,\"longitude\":19.8}", web)!);
Try("JSON \"NaN\" u navodnicima", () => JsonSerializer.Deserialize<P>("{\"latitude\":\"NaN\",\"longitude\":\"NaN\"}", web)!);
var quiz = new Location(45.25, 19.85);
Try("Udaljenost od Beograda", () => quiz.DistanceInMetersTo(new Location(44.8, 20.46)));
Try("Udaljenost od NaN", () => quiz.DistanceInMetersTo(new Location(double.NaN, double.NaN)));
Try("NaN odbijen kao predaleko (domet 100 m)?", () => quiz.DistanceInMetersTo(new Location(double.NaN, double.NaN)) > 100);
record P(double Latitude, double Longitude);
