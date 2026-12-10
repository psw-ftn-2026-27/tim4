using AutoMapper;
using Exploration.Application.KeyPointNarrations;
using Exploration.Application.Tours;
using Exploration.Domain.Tours;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourAuthoring;

public sealed class TourAuthoringService
{
    private readonly ITourRepository _tourRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IPaymentApi _paymentApi;
    private readonly IKeyPointNarrationRepository _narrationRepository;
    private readonly TourPublishing _tourPublishing;

    public TourAuthoringService(ITourRepository tourRepository, IUnitOfWork unitOfWork, IMapper mapper, IPaymentApi paymentApi,
        IKeyPointNarrationRepository narrationRepository, TourPublishing tourPublishing)
    {
        _tourRepository = tourRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _paymentApi = paymentApi;
        _narrationRepository = narrationRepository;
        _tourPublishing = tourPublishing;
    }

    public async Task<TourDto> CreateAsync(Guid authorId, CreateTourDto dto)
    {
        var groupSize = new RecommendedGroupSize(dto.RecommendedGroupSizeMin, dto.RecommendedGroupSizeMax);
        var tour = new Tour(authorId, dto.Name, dto.Description, dto.Difficulty, dto.Tags, groupSize);

        _tourRepository.Add(tour);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<TourDto>(tour);
    }

    public async Task AddTransportTimeAsync(Guid tourId, Guid authorId, TransportTimeDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.AddTransportTime(dto.Transport, dto.Minutes);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task PublishAsync(Guid tourId, Guid authorId, PublishTourDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);
        var pricing = new TourPricing(dto.PricingType, dto.PricingAmount);
        var narrations = await _narrationRepository.GetByTourAsync(tour.Id);

        _tourPublishing.Publish(tour, narrations, pricing);
        await _paymentApi.CreateProductAsync(new CreateProductRequest(tour.Id, tour.Name, tour.AuthorId, pricing.PriceInEc()));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ArchiveAsync(Guid tourId, Guid authorId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.Archive();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ReactivateAsync(Guid tourId, Guid authorId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.Reactivate();
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Tour> GetOwnedTourAsync(Guid tourId, Guid authorId)
    {
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null || tour.AuthorId != authorId)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        return tour;
    }
}
