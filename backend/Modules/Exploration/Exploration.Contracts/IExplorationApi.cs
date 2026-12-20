namespace Exploration.Contracts;

public interface IExplorationApi
{
    // True when the tourist has ever started the tour, whether that session is in progress, completed or abandoned.
    // An unknown tour returns false.
    Task<bool> HasEverStartedTourAsync(Guid touristId, Guid tourId);
}
