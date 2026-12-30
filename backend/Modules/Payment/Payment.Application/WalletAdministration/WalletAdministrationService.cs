using Identity.Contracts;
using Notifications.Contracts;
using Payment.Application.Wallets;
using Payment.Domain.Wallets;
using Shared.Domain.Exceptions;

namespace Payment.Application.WalletAdministration;

public sealed class WalletAdministrationService
{
    private readonly IIdentityApi _identityApi;
    private readonly IWalletRepository _walletRepository;
    private readonly INotificationsApi _notifications;
    private readonly IUnitOfWork _unitOfWork;

    public WalletAdministrationService(IIdentityApi identityApi, IWalletRepository walletRepository,
        INotificationsApi notifications, IUnitOfWork unitOfWork)
    {
        _identityApi = identityApi;
        _walletRepository = walletRepository;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    public async Task CreditAsync(Guid userId, Guid administratorId, CreditWalletDto dto)
    {
        if (!await _identityApi.ExplorerExistsAsync(userId))
        {
            throw new NotFoundException("Korisnik sa ulogom istraživača ne postoji.");
        }

        var wallet = await _walletRepository.GetByUserIdAsync(userId);
        if (wallet is null)
        {
            wallet = new Wallet(userId);
            _walletRepository.Add(wallet);
        }

        wallet.Credit(dto.Amount, administratorId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();

        await _notifications.SendAsync(userId, NotificationType.Payment, "Stigla je uplata",
            $"Na vaš novčanik je uplaćeno {dto.Amount} EC.", "/payment");
    }

    public async Task ReversePaymentAsync(Guid userId, Guid transactionId, Guid administratorId)
    {
        var wallet = await _walletRepository.GetByUserIdAsync(userId)
            ?? throw new NotFoundException("Novčanik korisnika ne postoji.");

        wallet.ReversePayment(transactionId, administratorId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();

        var reversed = wallet.Transactions.Single(transaction => transaction.Id == transactionId);
        await _notifications.SendAsync(userId, NotificationType.Payment, "Uplata je stornirana",
            $"Uplata od {reversed.Amount} EC na vaš novčanik je stornirana.", "/payment");
    }
}
