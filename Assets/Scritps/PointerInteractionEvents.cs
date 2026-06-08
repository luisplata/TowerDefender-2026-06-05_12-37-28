using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine;

namespace Scritps
{
    [DisallowMultipleComponent]
    internal class PointerInteractionEvents : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public event Action Clicked;
        public event Action MouseEnter;
        public event Action MouseExit;

        private void Awake()
        {
            if (GetComponent<Collider>() == null)
            {
                gameObject.AddComponent<BoxCollider>();
            }
        }

public void OnPointerClick(PointerEventData eventData)
        {
            Clicked?.Invoke();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            MouseEnter?.Invoke();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            MouseExit?.Invoke();
        }







    }
}
