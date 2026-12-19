using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Store Input.mousePosition and mouse screen conversions in a variable(s)
    /// </summary>
    [Serializable]
    [CommandInfo("Input",
                 "Get Mouse Position",
                 "Store various interpretations of Input.mousePosition",
                 priority: 1)]
    public class GetMousePosition : Hyphommand
    {
        [ContentTypeConstraint(typeof(Vector2))]
        [SerializeField] protected internal VariableReference _screenPosition = new VariableReference();

        [ContentTypeConstraint(typeof(Vector2))]
        [SerializeField] protected internal VariableReference _viewPosition = new VariableReference();

        [ContentTypeConstraint(typeof(Vector3))]
        [SerializeField] protected internal VariableReference _worldPosition = new VariableReference();

        [ContentTypeConstraint(typeof(Vector3))]
        [SerializeField] protected internal VariableReference _worldDirection = new VariableReference();

        public override void OnEnter()
        {
            base.OnEnter();
            Camera camera = Camera.main;

#if ENABLE_INPUT_SYSTEM
            Vector2 mousePos = UnityEngine.InputSystem.Mouse.current?.position.ReadValue() ?? Vector2.zero;
#else
            Vector2 mousePos = Input.mousePosition;
#endif

            if (_screenPosition.Variable != null)
            {
                _screenPosition.SetValue(mousePos);
            }

            // The rest need a camera to convert with
            if (camera == null)
            {
                Debug.LogWarning($"{LocationIdentifier}: There's no main Camera to convert the " +
                    "mouse position with.");
                Continue();
                return;
            }

            if (_viewPosition.Variable != null)
            {
                _viewPosition.SetValue((Vector2)camera.ScreenToViewportPoint(mousePos));
            }

            Vector3 screenWithDepth = mousePos;
            screenWithDepth.z = camera.nearClipPlane;
            if (_worldPosition.Variable != null)
            {
                _worldPosition.SetValue(camera.ScreenToWorldPoint(screenWithDepth));
            }

            if (_worldDirection.Variable != null)
            {
                _worldDirection.SetValue(camera.ScreenPointToRay(screenWithDepth).direction);
            }

            Continue();
        }

        public override string GetSummary()
        {
            string result = "";
            foreach (VariableReference reference in new[]
                { _screenPosition, _viewPosition, _worldPosition, _worldDirection })
            {
                if (reference.Variable != null)
                {
                    result += reference.Variable.Key + " ";
                }
            }

            return result;
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_screenPosition.Variable, variable) ||
                ReferenceEquals(_viewPosition.Variable, variable) ||
                ReferenceEquals(_worldPosition.Variable, variable) ||
                ReferenceEquals(_worldDirection.Variable, variable) ||
                base.HasReference(variable);
        }
    }
}
