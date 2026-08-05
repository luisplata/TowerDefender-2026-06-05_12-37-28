using UnityEngine;

namespace TowerDefender.Infrastructure.Legacy
{
    /// <summary>
    /// 2D path node (PR 1c, D3): V2 replacement for the shared Assembly-CSharp
    /// PointToPath, with the same SetNext contract. Decouples the 2D chain from
    /// the 3D-legacy type so the migrated mediators compile in the V2 asmdef.
    /// </summary>
    public class PathNode2D : MonoBehaviour
    {
        [SerializeField] private PathNode2D nextPointToPath;

        public PathNode2D NextPointToPath => nextPointToPath;

        public void SetNext(PathNode2D next) => nextPointToPath = next;
    }
}
