using UnityEngine;

namespace Scritps
{
    public class PointToPath : MonoBehaviour
    {
        [SerializeField] private PointToPath nextPointToPath;

        public PointToPath NextPointToPath => nextPointToPath;

        public void SetNext(PointToPath next) => nextPointToPath = next;
    }
}