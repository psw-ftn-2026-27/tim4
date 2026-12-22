using Games.Application.TreasureHunts;
using Games.Domain.LocationChallenges;
using Games.Domain.Quizzes;
using Games.Domain.TreasureHunts;
using Shared.Application;
using Shared.Domain.Exceptions;
using Shared.Domain.Images;

namespace Games.Application.TreasureHuntAuthoring;

public sealed class TreasureHuntAuthoringService
{
    private readonly ITreasureHuntRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IImageStorage _imageStorage;

    public TreasureHuntAuthoringService(
        ITreasureHuntRepository repository, IUnitOfWork unitOfWork, IImageStorage imageStorage)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _imageStorage = imageStorage;
    }

    public async Task<Guid> CreateAsync(TreasureHuntContentDto content)
    {
        var quiz = CreateQuiz(content.Quiz);
        var locationChallenges = await CreateLocationChallengesAsync(content.LocationChallenges, null);

        var hunt = new TreasureHunt(content.Name, content.Description, content.XpReward, quiz, locationChallenges);
        _repository.Add(hunt);
        await _unitOfWork.SaveChangesAsync();
        return hunt.Id;
    }

    public async Task EditAsync(Guid id, TreasureHuntContentDto content)
    {
        var hunt = await GetHuntAsync(id);
        var oldPhotos = hunt.PhotoUrls();
        var quiz = CreateQuiz(content.Quiz);
        var locationChallenges = await CreateLocationChallengesAsync(content.LocationChallenges, hunt);

        hunt.Edit(content.Name, content.Description, content.XpReward, quiz, locationChallenges);
        await _unitOfWork.SaveChangesAsync();

        await DeletePhotosAsync(oldPhotos.Except(hunt.PhotoUrls()));
    }

    public async Task DeleteAsync(Guid id)
    {
        var hunt = await GetHuntAsync(id);
        var photos = hunt.PhotoUrls();

        hunt.EnsureCanBeDeleted();
        _repository.Remove(hunt);
        await _unitOfWork.SaveChangesAsync();

        await DeletePhotosAsync(photos);
    }

    private static HuntQuiz CreateQuiz(HuntQuizContentDto quiz)
    {
        var questions = (quiz.Questions ?? [])
            .Select(question => new HuntQuestion(
                question.Text,
                (question.Options ?? [])
                    .Select(option => new AnswerOption(option.Text, option.IsCorrect))
                    .ToList()))
            .ToList();
        return new HuntQuiz(questions, new Location(quiz.Latitude, quiz.Longitude), quiz.RangeInMeters);
    }

    private async Task<List<HuntLocationChallenge>> CreateLocationChallengesAsync(
        List<HuntLocationChallengeContentDto>? challenges, TreasureHunt? editedHunt)
    {
        var locationChallenges = new List<HuntLocationChallenge>();
        foreach (var challenge in challenges ?? [])
        {
            var start = new ChallengeLocation(challenge.StartLatitude, challenge.StartLongitude);
            var hiddenLocations = new List<HiddenLocation>();
            foreach (var point in challenge.HiddenLocations ?? [])
            {
                var location = new ChallengeLocation(point.Latitude, point.Longitude);
                var photo = await GetPhotoAsync(point, editedHunt);
                hiddenLocations.Add(new HiddenLocation(location, photo));
            }

            locationChallenges.Add(new HuntLocationChallenge(start, hiddenLocations));
        }

        return locationChallenges;
    }

    // On edit, a point that sends no new photo but names an existing point keeps that point's photo.
    // Otherwise the new photo is stored; a missing one is rejected by ImageFile.
    private async Task<string> GetPhotoAsync(HuntHiddenLocationContentDto point, TreasureHunt? editedHunt)
    {
        if (editedHunt is not null && point.Image is null && point.PointId is Guid keptPointId)
        {
            return editedHunt.PhotoOf(keptPointId);
        }

        return await _imageStorage.SaveAsync(new ImageFile(point.Image ?? []));
    }

    private async Task DeletePhotosAsync(IEnumerable<string> photos)
    {
        foreach (var photo in photos)
        {
            await _imageStorage.DeleteAsync(photo);
        }
    }

    private async Task<TreasureHunt> GetHuntAsync(Guid id)
    {
        return await _repository.GetByIdAsync(id)
            ?? throw new NotFoundException("Potraga ne postoji.");
    }
}
