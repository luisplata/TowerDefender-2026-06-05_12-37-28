using UnityEngine;
using System.Collections.Generic;

namespace Scritps
{
	public class TowerMediator : MonoBehaviour
	{
		[SerializeField] private Color selectedColor = Color.yellow;
		[SerializeField] private Bullet bulletPrefab;
		[SerializeField] private float fireRange = 5f;
		[SerializeField] private float fireRate = 1f;

		private PointerInteractionEvents _pointerEvents;
		private Renderer _renderer;
		private Color _originalColor;
		private bool _selected;
		private float _nextFireTime;

		private void Awake()
		{
			_pointerEvents = GetComponent<PointerInteractionEvents>();
			if (_pointerEvents == null)
			{
				_pointerEvents = gameObject.AddComponent<PointerInteractionEvents>();
			}

			_pointerEvents.Clicked += ToggleSelection;

			_renderer = GetComponentInChildren<Renderer>();
			if (_renderer != null)
			{
				_originalColor = _renderer.material.color;
			}
		}

		private void OnDestroy()
		{
			if (_pointerEvents != null)
			{
				_pointerEvents.Clicked -= ToggleSelection;
			}
		}

		private void Update()
		{
			if (Time.time >= _nextFireTime)
			{
				EnemyMediator target = FindClosestEnemy();
				if (target != null)
				{
					Fire(target);
					_nextFireTime = Time.time + 1f / fireRate;
				}
			}
		}

		private void Fire(EnemyMediator target)
		{
			if (bulletPrefab == null) return;

			Bullet bullet = Instantiate(bulletPrefab, transform.position + Vector3.up * 1.5f, Quaternion.identity);
			bullet.Launch(this, target.transform.position);
		}

		private EnemyMediator FindClosestEnemy()
		{
			EnemyMediator[] enemies = Object.FindObjectsByType<EnemyMediator>(FindObjectsSortMode.None);
			EnemyMediator closest = null;
			float minDistance = fireRange;

			foreach (var enemy in enemies)
			{
				float distance = Vector3.Distance(transform.position, enemy.transform.position);
				if (distance < minDistance)
				{
					minDistance = distance;
					closest = enemy;
				}
			}

			return closest;
		}

		public void OnBulletHit(EnemyMediator enemy)
		{
			Debug.Log($"Tower {name} hit enemy {enemy.name}!");
			// Here you could add damage logic: enemy.TakeDamage(damage);
		}

		private void ToggleSelection()
		{
			_selected = !_selected;

			if (_renderer != null)
			{
				_renderer.material.color = _selected ? selectedColor : _originalColor;
			}

			Debug.Log($"Tower clicked: {name}");
		}
	}
}