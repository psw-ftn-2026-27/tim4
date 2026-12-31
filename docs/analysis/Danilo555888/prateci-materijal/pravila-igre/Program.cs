using Games.Domain.Quizzes; using Games.Domain.QuizAttempts; using Games.Domain.Districts;
using Games.Domain.LocationChallenges; using Games.Domain.SocialChallenges; using Games.Domain.SocialChallengeRuns;
var player = Guid.NewGuid(); var now = DateTime.UtcNow;
List<Question> Qs() => Enumerable.Range(1, 4).Select(i => new Question("P" + i, 10, [new AnswerOption("da", true), new AnswerOption("ne", false)])).ToList();
var place = new Location(45.25, 19.85);
var quiz = new Quiz("K", "U", Qs(), place, 100); quiz.Publish();
var attempt = new QuizAttempt(quiz.Id, player); var answering = new QuizAnswering();
for (var i = 0; i < 3; i++) answering.Answer(quiz, attempt, quiz.Questions[i].Id, [0], now);
quiz.ReturnToDraft(); quiz.Edit("K", "U", Qs(), place, 100); quiz.Publish();
Games.Domain.Experience.EarnedXp? award = null;
for (var i = 0; i < 4; i++) award = answering.Answer(quiz, attempt, quiz.Questions[i].Id, [0], now);
Console.WriteLine($"1) Kviz vredi {quiz.TotalXp()} XP, igrac dobio {award!.Xp} XP");

var spot = new ChallengeLocation(45.25, 19.85);
var ids = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToList();
var district = new District("D", "O", [new(45, 19), new(45, 21), new(46, 21), new(46, 19)], ids, ids.ToDictionary(x => x, _ => spot));
var start = new DateTime(2026, 6, 1, 10, 0, 0, DateTimeKind.Utc);
district.RecordCompletion(player, ids[0], start);
SocialChallenge Make() { var c = new SocialChallenge("S", new ActivityTime(new TimeOnly(0, 0), new TimeOnly(23, 59, 59)), 2, 50, 100, "Bravo", 45.25, 19.85); c.Publish(); return c; }
var social = Make(); var joining = new SocialChallengeJoining(); SocialChallengeRun? run = null; var accepted = 0;
for (var day = 1; day <= 30; day++) {
  var t = start.AddDays(day);
  var already = run?.IsActiveParticipant(player, t) == true;
  run = joining.Join(social, run, [], player, spot, t);
  if (!already) { district.RecordActivation(player, t); accepted++; }
}
Console.WriteLine($"2) Isti neresen izazov aktiviran {accepted} dana; kvart i dalje njegov: {district.OwnerId == player}, rok: {district.DefenseDueAtUtc:yyyy-MM-dd}");

var s2 = Make(); var a = Guid.NewGuid(); var b = Guid.NewGuid();
var r2 = joining.Join(s2, null, [], a, spot, now); joining.Join(s2, r2, [], b, spot, now);
s2.Retire();
Console.WriteLine($"3) Povucen izazov ({s2.Status}) i dalje dodeljuje nagrade: {r2.ReportLocation(s2, a, spot, now.AddSeconds(2)).Count}");
