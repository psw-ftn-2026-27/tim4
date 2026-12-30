// Small "modules" for the reader to read. They are samples on purpose: a test over another team's
// real code would fail when that team renames a method, and would block their pull request.

namespace CodeMap.Tests.Samples.Jobs.Contracts
{
    public interface ISampleJobHandler
    {
        Task RunAsync();
    }
}

namespace CodeMap.Tests.Samples.Payment.Contracts
{
    public interface ISampleAccessApi
    {
        Task<bool> HasAccessAsync(Guid userId);

        Task<int> CountUnusedAsync();
    }
}

namespace CodeMap.Tests.Samples.Payment.Domain
{
    public sealed record SampleReceipt(Guid BuyerId);

    public interface ISamplePurchaseReads
    {
        Task<bool> ExistsAsync(Guid userId);
    }
}

namespace CodeMap.Tests.Samples.Payment.Infrastructure
{
    using CodeMap.Tests.Samples.Payment.Domain;

    public sealed class SamplePurchaseReads : ISamplePurchaseReads
    {
        private readonly List<Guid> _buyers = [];

        public async Task<bool> ExistsAsync(Guid userId)
        {
            await Task.Yield();
            return _buyers.Any(buyer => IsSame(buyer, userId));
        }

        private static bool IsSame(Guid left, Guid right) => left == right;
    }
}

namespace CodeMap.Tests.Samples.Payment.Application
{
    using CodeMap.Tests.Samples.Exploration.Contracts;
    using CodeMap.Tests.Samples.Jobs.Contracts;
    using CodeMap.Tests.Samples.Payment.Contracts;
    using CodeMap.Tests.Samples.Payment.Domain;

    public sealed class SampleAccessQueries : ISampleAccessApi
    {
        private readonly ISamplePurchaseReads _reads;
        private readonly ISampleTourApi _tours;

        public SampleAccessQueries(ISamplePurchaseReads reads, ISampleTourApi tours)
        {
            _reads = reads;
            _tours = tours;
        }

        public async Task<bool> HasAccessAsync(Guid userId) =>
            await _tours.ExistsAsync(userId) && await _reads.ExistsAsync(userId);

        public Task<int> CountUnusedAsync() => Task.FromResult(0);
    }

    public sealed class SampleReminder : ISampleJobHandler
    {
        public Task RunAsync() => Task.CompletedTask;
    }
}

namespace CodeMap.Tests.Samples.Exploration.Contracts
{
    public interface ISampleTourApi
    {
        Task<bool> ExistsAsync(Guid tourId);
    }
}

namespace CodeMap.Tests.Samples.Exploration.Application
{
    using CodeMap.Tests.Samples.Payment.Contracts;

    public sealed class SampleBrowsing
    {
        private readonly ISampleAccessApi _access;

        public SampleBrowsing(ISampleAccessApi access)
        {
            _access = access;
        }

        // The call sits in a local function and a lambda of an async method.
        public async Task<bool[]> CheckAsync(IEnumerable<Guid> userIds)
        {
            Task<bool> Check(Guid userId) => _access.HasAccessAsync(userId);

            return await Task.WhenAll(userIds.Select(async userId => await Check(userId)));
        }
    }
}
