using UnityEngine;

namespace Scritps
{
    public class PointToTower : MonoBehaviour
    {
        [SerializeField] private TowerMediator towerMediator;
        private TowerMediator _towerInstance;

        private PointerInteractionEvents _pointerEvents;

        private void Awake()
        {
            _pointerEvents = GetComponent<PointerInteractionEvents>();
            if (_pointerEvents == null)
            {
                _pointerEvents = gameObject.AddComponent<PointerInteractionEvents>();
            }

            _pointerEvents.Clicked += NotifyTowerClicked;
        }

        private void OnDestroy()
        {
            if (_pointerEvents != null)
            {
                _pointerEvents.Clicked -= NotifyTowerClicked;
            }
        }

        private void NotifyTowerClicked()
        {
            if (towerMediator == null) return;

            var gl = ServiceLocator.Get<IGameLoop>();
            if (gl == null || !gl.SpendMoney(towerMediator.Cost)) return;

            _towerInstance = Instantiate(towerMediator, transform.position, Quaternion.identity);
            _pointerEvents.enabled = false;
        }
    }
}