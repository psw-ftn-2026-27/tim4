using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Exploration.Contracts;
using FluentAssertions;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application.Refund;
using Payment.Application.RefundAdministration;
using Payment.Domain.Refunds;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.Refund;

public sealed class PersonalRefundExecutionTests : BaseIntegrationTest
{
    public PersonalRefundExecutionTests(PaymentApiFactory factory) : base(factory) { }

    [Theory]
    [InlineData(true)]
    [InlineData(null)]
    public async Task A_personal_request_requires_confirmation_that_the_tour_is_unstarted(bool? started)
    {
        var purchase = PurchaseSeed.Completed;
        var item = purchase.Items[0];
        using var host = Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<IExplorationApi>(new ExecutionCheck(PurchaseSeed.Buyer, item.EntityId, started))));
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            Factory.CreateAccessToken(PurchaseSeed.Buyer, "explorer"));

        var response = await client.PostAsJsonAsync("/api/payment/refunds",
            new RequestRefundDto(purchase.Id, item.Id, RefundReason.PersonalCircumstances, "Otkazano putovanje."));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.RefundRequests.AnyAsync(r => r.PurchaseItemId == item.Id && r.Status == RefundStatus.Pending))
            .Should().BeFalse();
    }

    [Fact]
    public async Task Approval_rechecks_the_buyer_and_tour_when_the_tour_started_after_submission()
    {
        var request = RefundRequestSeed.Ready;
        var item = PurchaseSeed.CompletedWithGiftCard.Items[1];
        using var host = Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<IExplorationApi>(new ExecutionCheck(request.BuyerId, item.EntityId, true))));
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            Factory.CreateAccessToken(WellKnownUsers.Administrator, "administrator"));

        var response = await client.PostAsJsonAsync($"/api/payment/refunds/administration/{request.Id}/approve",
            new RefundDecisionDto("Opravdano"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.RefundRequests.SingleAsync(r => r.Id == request.Id)).Status.Should().Be(RefundStatus.Pending);
        (await context.Wallets.SingleAsync(w => w.UserId == request.BuyerId)).Balance
            .Should().Be(PurchaseSeed.GiftCardWallet.Balance);
    }

    private sealed class ExecutionCheck : IExplorationApi
    {
        private readonly Guid _buyerId;
        private readonly Guid _tourId;
        private readonly bool? _started;

        public ExecutionCheck(Guid buyerId, Guid tourId, bool? started)
        {
            _buyerId = buyerId;
            _tourId = tourId;
            _started = started;
        }

        public Task<bool> HasEverStartedTourAsync(Guid touristId, Guid tourId)
        {
            if (touristId != _buyerId || tourId != _tourId) return Task.FromResult(false);
            return Task.FromResult(_started ?? throw new TimeoutException());
        }
    }
}
