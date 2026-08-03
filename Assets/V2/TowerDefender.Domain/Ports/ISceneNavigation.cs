namespace TowerDefender.Domain.Ports
{
    /// <summary>
    /// Driven port (hexagon): lets the Application orchestrate scene navigation
    /// without coupling to Unity. Pure contract — no UnityEngine references
    /// (Domain asmdef is noEngineReferences:true).
    /// </summary>
    public interface ISceneNavigation
    {
        void StartGame();
    }
}
