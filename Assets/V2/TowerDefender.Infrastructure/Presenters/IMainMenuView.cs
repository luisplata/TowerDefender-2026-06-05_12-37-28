using System;

namespace TowerDefender.Infrastructure.Presenters
{
    /// <summary>
    /// View abstraction for the Main Menu. Exposes a single StartedClicked event
    /// that the MainMenuPresenter subscribes to. Kept thin so the presenter is
    /// testable in isolation (fakes raise the event directly).
    /// </summary>
    public interface IMainMenuView
    {
        event Action StartedClicked;
    }
}