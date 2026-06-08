using UnityEngine;

namespace Scritps
{
    public class EnemyMediator : MonoBehaviour
    {
        private PointToPath _pointToPath;
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private float arriveDistance = 0.1f;

        public void Configure(PointToPath nextPointToPath)
        {
            _pointToPath = nextPointToPath;
        }

        private void FixedUpdate()
        {
            if (_pointToPath != null)
            {
                MoveToPoint();
            }
        }

        private void MoveToPoint()
        {
            Vector3 targetPosition = ExtractPointToMove();
            Vector3 moveDirection = targetPosition - transform.position;

            if (moveDirection.sqrMagnitude > 0.0001f)
            {
                Vector3 directionXZ = new Vector3(moveDirection.x, 0, moveDirection.z).normalized;
                transform.rotation = Quaternion.LookRotation(directionXZ);
            }

            transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.fixedDeltaTime);

            if (Vector3.Distance(transform.position, targetPosition) <= arriveDistance)
            {
                _pointToPath = _pointToPath.NextPointToPath;
            }
        }

        private Vector3 ExtractPointToMove()
        {
            return _pointToPath.transform.position;
        }
    }
}