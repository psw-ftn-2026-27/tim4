# Mutation testing results

Planted 116 random bugs in the Domain and Application layers; 11 did not compile. The tests caught **82 of 105 (78%)**; 23 survived.

Not covered: Infrastructure, Api, CodeMap, Identity, Shared and the frontend. Survivors were not checked by hand, so some may be harmless or guarded elsewhere. It is a sample, not every possible bug.

| Module | Caught | Valid |
|---|---|---|
| Exploration | 27 | 30 |
| Games | 20 | 29 |
| Social | 0 | 1 |
| Jobs | 5 | 6 |
| Notifications | 4 | 4 |
| Positions | 0 | 2 |
| Mail | 1 | 1 |
| Payment | 25 | 32 |

## Surviving bugs

### `Exploration/Exploration.Domain/LocationSearchRecords/SearchArea.cs:47` (boundary)

```csharp
// original
&& location.Longitude >= West && location.Longitude <= East;
// planted
&& location.Longitude >= West && location.Longitude < East;
```

### `Exploration/Exploration.Application/TourPlanning/TourPlanningQueries.cs:32` (logic)

```csharp
// original
var missing = MissingKeyPointsDto.Of(plan, isPurchased || tour.AuthorId == touristId);
// planted
var missing = MissingKeyPointsDto.Of(plan, isPurchased && tour.AuthorId == touristId);
```

### `Exploration/Exploration.Domain/Tours/DetailFrame.cs:22` (logic)

```csharp
// original
if (width <= 0 || height <= 0)
// planted
if (width <= 0 && height <= 0)
```

### `Games/Games.Application/DistrictBrowsing/DistrictBrowsingQueries.cs:74` (arithmetic)

```csharp
// original
offset + index + 1, names.GetValueOrDefault(entry.PlayerId), entry.Score,
// planted
offset - index + 1, names.GetValueOrDefault(entry.PlayerId), entry.Score,
```

### `Games/Games.Domain/LocationChallenges/LocationChallenge.cs:27` (remove-guard)

```csharp
// original
throw new DomainException("Naziv izazova mora imati od 1 do 200 znakova.");
// planted
{ }
```

### `Games/Games.Domain/Districts/District.cs:206` (arithmetic)

```csharp
// original
- (end.Latitude - start.Latitude) * (point.Longitude - start.Longitude);
// planted
- (end.Latitude + start.Latitude) * (point.Longitude - start.Longitude);
```

### `Games/Games.Domain/SocialChallengeRuns/SocialChallengeRun.cs:86` (remove-guard)

```csharp
// original
throw new DomainException("Izvedba izazova je već rešena.");
// planted
{ }
```

### `Games/Games.Domain/Districts/DistrictStatistics.cs:19` (arithmetic)

```csharp
// original
previousRank - rank,
// planted
previousRank + rank,
```

### `Games/Games.Domain/SocialChallengeRuns/SocialChallengeRun.cs:74` (logic)

```csharp
// original
return _participants.Any(participant => participant.UserId == userId && IsActive(participant, now));
// planted
return _participants.Any(participant => participant.UserId == userId || IsActive(participant, now));
```

### `Games/Games.Domain/TreasureHunts/HuntQuiz.cs:35` (remove-guard)

```csharp
// original
throw new DomainException("Opseg aktivacije kviza potrage mora biti veći od nule.");
// planted
{ }
```

### `Games/Games.Domain/PersonalGoals/PersonalGoal.cs:92` (arithmetic)

```csharp
// original
Progress += Math.Min(increase, Target - Progress);
// planted
Progress += Math.Min(increase, Target + Progress);
```

### `Games/Games.Application/TreasureHuntPlaying/TreasureHuntPlayingQueries.cs:121` (logic)

```csharp
// original
isSolved || attempt.FoundPointIds.Contains(point.PointId)))
// planted
isSolved && attempt.FoundPointIds.Contains(point.PointId)))
```

### `Social/Social.Domain/Blogs/Blog.cs:79` (remove-guard)

```csharp
// original
throw new DomainException("Comments are allowed only on a published blog.");
// planted
{ }
```

### `Jobs/Jobs.Domain/RecurringJobs/RecurringJob.cs:60` (remove-guard)

```csharp
// original
throw new DomainException("Interval periodičnog posla mora biti pozitivan.");
// planted
{ }
```

### `Positions/Positions.Domain/TouristPositions/Coordinates.cs:16` (boundary)

```csharp
// original
if (longitude < -180 || longitude > 180)
// planted
if (longitude < -180 || longitude >= 180)
```

### `Positions/Positions.Domain/TouristPositions/Coordinates.cs:12` (boundary)

```csharp
// original
if (latitude < -90 || latitude > 90)
// planted
if (latitude < -90 || latitude >= 90)
```

### `Payment/Payment.Domain/Wallets/Wallet.cs:81` (remove-guard)

```csharp
// original
throw new DomainException("Za ovu stavku je vec izvrsen povracaj.");
// planted
{ }
```

### `Payment/Payment.Domain/Wallets/Wallet.cs:53` (logic)

```csharp
// original
if (payments.Count == 0 || payments.Select(payment => payment.EntityId).Distinct().Count() != payments.Count)
// planted
if (payments.Count == 0 && payments.Select(payment => payment.EntityId).Distinct().Count() != payments.Count)
```

### `Payment/Payment.Domain/Refunds/RefundRiskAssessment.cs:41` (boundary)

```csharp
// original
&& paid.Count(item => item.PurchasedAt >= now.AddDays(-30)) >= 3;
// planted
&& paid.Count(item => item.PurchasedAt >= now.AddDays(-30)) > 3;
```

### `Payment/Payment.Domain/Refunds/RefundApproval.cs:13` (logic)

```csharp
// original
if (request.PurchaseId != purchase.Id || request.BuyerId != purchase.UserId || wallet.UserId != request.BuyerId)
// planted
if (request.PurchaseId != purchase.Id && request.BuyerId != purchase.UserId || wallet.UserId != request.BuyerId)
```

### `Payment/Payment.Domain/Refunds/RefundRiskNarrative.cs:18` (logic)

```csharp
// original
&& (double)pattern.PeerSupportedItems / pattern.UnapprovedItems >= 0.5;
// planted
|| (double)pattern.PeerSupportedItems / pattern.UnapprovedItems >= 0.5;
```

### `Payment/Payment.Domain/ShoppingCarts/ShoppingCart.cs:123` (logic)

```csharp
// original
if (CheckoutId is null || CheckoutId != checkoutId || _items.Count == 0)
// planted
if (CheckoutId is null && CheckoutId != checkoutId || _items.Count == 0)
```

### `Payment/Payment.Domain/Refunds/RefundRiskAssessment.cs:43` (logic)

```csharp
// original
var enough = paid.Count >= 5 && requestedItems >= 3;
// planted
var enough = paid.Count >= 5 || requestedItems >= 3;
```
