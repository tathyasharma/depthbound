using Depthbound.Logic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Depthbound
{
    /// <summary>Discrete key presses for a turn based game. Supports both Unity input backends.</summary>
    public static class Keys
    {
        public static Pos DirectionPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                if (k == null) return Pos.Zero;
                if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) return Pos.Up;
                if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) return Pos.Down;
                if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) return Pos.Left;
                if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) return Pos.Right;
#else
                if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) return Pos.Up;
                if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) return Pos.Down;
                if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) return Pos.Left;
                if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) return Pos.Right;
#endif
                return Pos.Zero;
            }
        }

        public static bool WaitPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                return k != null && (k.spaceKey.wasPressedThisFrame || k.periodKey.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Period);
#endif
            }
        }

        public static bool DescendPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                return k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
            }
        }

        public static bool RestartPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                return k != null && (k.rKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Return);
#endif
            }
        }
    }
}
