namespace TowerDefender.Domain.UseCases
{
    /// <summary>
    /// Use-case contract for starting the game. Defined in Domain as a pure
    /// contract; implemented by Application (StartGameUseCase).
    /// </summary>
    public interface IStartGame
    {
        void Execute();
    }
}
