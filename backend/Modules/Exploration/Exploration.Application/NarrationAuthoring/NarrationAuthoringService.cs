using Exploration.Application.KeyPointNarrations;
using Exploration.Application.Tours;
using Exploration.Domain.KeyPointNarrations;
using Exploration.Domain.Tours;
using Shared.Application;
using Shared.Domain.Exceptions;

namespace Exploration.Application.NarrationAuthoring;

public sealed class NarrationAuthoringService
{
    private readonly ITourRepository _tourRepository;
    private readonly IKeyPointNarrationRepository _narrationRepository;
    private readonly IAudioStorage _audioStorage;
    private readonly ISpeechSynthesizer _speechSynthesizer;
    private readonly NarrationEditing _narrationEditing;
    private readonly IUnitOfWork _unitOfWork;

    public NarrationAuthoringService(
        ITourRepository tourRepository,
        IKeyPointNarrationRepository narrationRepository,
        IAudioStorage audioStorage,
        ISpeechSynthesizer speechSynthesizer,
        NarrationEditing narrationEditing,
        IUnitOfWork unitOfWork)
    {
        _tourRepository = tourRepository;
        _narrationRepository = narrationRepository;
        _audioStorage = audioStorage;
        _speechSynthesizer = speechSynthesizer;
        _narrationEditing = narrationEditing;
        _unitOfWork = unitOfWork;
    }

    public async Task AddTakeAsync(Guid tourId, Guid keyPointId, Guid authorId, AddNarrationTakeDto dto, byte[]? audio)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);
        var narration = await _narrationRepository.GetByKeyPointAsync(keyPointId);
        var audioFile = new AudioFile(audio ?? []);
        var fileName = await _audioStorage.SaveAsync(audioFile);
        var source = dto.IsRecorded ? NarrationSource.Recorded : NarrationSource.Uploaded;
        var content = new NarrationTakeContent(source, new AudioClip(fileName, dto.DurationInSeconds),
            new Transcript(dto.Transcript), null);

        await StoreTakeAsync(tour, keyPointId, authorId, narration, content);
    }

    public async Task GenerateTakeAsync(Guid tourId, Guid keyPointId, Guid authorId, GenerateNarrationTakeDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);
        var narration = await _narrationRepository.GetByKeyPointAsync(keyPointId);
        // Checked before the speech service is called, so a take that would be refused (a blank text, an
        // unknown voice, a published tour, a full story) costs no synthesis.
        var transcript = new Transcript(dto.Transcript);
        var voice = new VoiceSettings(dto.Voice, dto.Speed);
        _narrationEditing.EnsureCanAddTake(tour, keyPointId, authorId, narration);
        var speech = await _speechSynthesizer.SynthesizeAsync(transcript.Text, voice.Voice, voice.Speed);
        var fileName = await _audioStorage.SaveAsync(new AudioFile(speech.Content));
        // The length comes from the synthesizer, not from the client.
        var content = new NarrationTakeContent(NarrationSource.Generated,
            new AudioClip(fileName, speech.DurationInSeconds), transcript, voice);

        await StoreTakeAsync(tour, keyPointId, authorId, narration, content);
    }

    public async Task RemoveTakeAsync(Guid tourId, Guid keyPointId, Guid takeId, Guid authorId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);
        var narration = await GetNarrationAsync(keyPointId);
        var fileName = narration.GetTake(takeId).Audio.Address;

        _narrationEditing.RemoveTake(tour, authorId, narration, takeId);
        await _unitOfWork.SaveChangesAsync();

        await _audioStorage.DeleteAsync(fileName);
    }

    public async Task ChooseActiveTakeAsync(Guid tourId, Guid keyPointId, Guid takeId, Guid authorId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);
        var narration = await GetNarrationAsync(keyPointId);

        _narrationEditing.ChooseActiveTake(tour, authorId, narration, takeId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task TrimTakeAsync(Guid tourId, Guid keyPointId, Guid takeId, Guid authorId, TrimNarrationTakeDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);
        var narration = await GetNarrationAsync(keyPointId);

        _narrationEditing.TrimTake(tour, authorId, narration, takeId, new AudioTrim(dto.StartInSeconds, dto.EndInSeconds));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveTakeTrimAsync(Guid tourId, Guid keyPointId, Guid takeId, Guid authorId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);
        var narration = await GetNarrationAsync(keyPointId);

        _narrationEditing.RemoveTakeTrim(tour, authorId, narration, takeId);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task StoreTakeAsync(Tour tour, Guid keyPointId, Guid authorId, KeyPointNarration? narration,
        NarrationTakeContent content)
    {
        var changed = _narrationEditing.AddTake(tour, keyPointId, authorId, narration, content, DateTime.UtcNow);
        if (narration is null)
        {
            _narrationRepository.Add(changed);
        }
        await _unitOfWork.SaveChangesAsync();
    }

    // Checked before the audio file is written, so a request for another author's tour leaves no file behind.
    private async Task<Tour> GetOwnedTourAsync(Guid tourId, Guid authorId)
    {
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null || tour.AuthorId != authorId)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        return tour;
    }

    private async Task<KeyPointNarration> GetNarrationAsync(Guid keyPointId)
    {
        return await _narrationRepository.GetByKeyPointAsync(keyPointId)
            ?? throw new NotFoundException($"Key point {keyPointId} has no story.");
    }
}
