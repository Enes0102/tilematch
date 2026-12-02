using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Core
{
    public sealed class PointerInput : MonoBehaviour
    {
        public event Action<Vector2> Pressed;

        private void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null)
            {
                return;
            }

            if (pointer.press.wasPressedThisFrame)
            {
                Pressed?.Invoke(pointer.position.ReadValue());
            }
        }
    }
}
