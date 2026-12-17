using UnityEngine.Serialization;
using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Store Input.mousePosition and mouse screen conversions in a variable(s)
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.GetMousePosition))]
    [CommandInfo("Input",
                 "Get Mouse Position",
                 "Store various interpretations of Input.mousePosition")]
    [AddComponentMenu("")]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class GetMousePosition : Command
    {
        [VariableProperty(typeof(Vector2Variable))]
        [SerializeField]
[FormerlySerializedAs("screenPosition")]
        protected Vector2Variable screenPosition;

        [Tooltip("If null, Camera.main is used")]
        protected Camera castCamera;

        [VariableProperty(typeof(Vector2Variable))]
        [SerializeField]
[FormerlySerializedAs("viewPosition")]
        protected Vector2Variable viewPosition;

        [VariableProperty(typeof(Vector3Variable))]
        [SerializeField]
[FormerlySerializedAs("worldPosition")]
        protected Vector3Variable worldPosition;

        [VariableProperty(typeof(Vector3Variable))]
        [SerializeField]
[FormerlySerializedAs("worldDirection")]
        protected Vector3Variable worldDirection;

        public override void OnEnter()
        {
            if (castCamera == null)
            {
                castCamera = Camera.main;
            }

#if ENABLE_INPUT_SYSTEM
            var mousePos = UnityEngine.InputSystem.Mouse.current?.position.ReadValue() ?? Vector2.zero;
#else
            var mousePos = Input.mousePosition;
#endif

            if (screenPosition != null)
            {
                screenPosition.Value = mousePos;
            }

            if (viewPosition != null)
            {
                viewPosition.Value = castCamera.ScreenToViewportPoint(mousePos);
            }

            if (worldPosition != null)
            {
                Vector3 screenWithZ = mousePos;
                screenWithZ.z = castCamera.nearClipPlane;
                worldPosition.Value = castCamera.ScreenToWorldPoint(screenWithZ);
            }

            if (worldDirection != null)
            {
                Vector3 screenWithZ = mousePos;
                screenWithZ.z = castCamera.nearClipPlane;
                worldDirection.Value = castCamera.ScreenPointToRay(screenWithZ).direction;
            }

            Continue();
        }

        public override string GetSummary()
        {
            return (screenPosition != null ? screenPosition.Key + " " : "") +
                    (castCamera != null ? castCamera.name + " " : "MainCam") +
                    (viewPosition != null ? viewPosition.Key + " " : "") +
                    (worldPosition != null ? worldPosition.Key + " " : "") +
                    (worldDirection != null ? worldDirection.Key + " " : "");
        }

        public override Color GetButtonColor()//
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(screenPosition, variable) || 
                ReferenceEquals(viewPosition, variable) ||
                ReferenceEquals(worldPosition, variable) ||
                ReferenceEquals(worldDirection, variable);
        }

        // The new-style references the successor takes. The old Variable fields above stay,
        // as this Command still runs on them until it's converted.
        [SerializeField, HideInInspector] protected VariableReference _screenPositionRef = new VariableReference();
        [SerializeField, HideInInspector] protected VariableReference _viewPositionRef = new VariableReference();
        [SerializeField, HideInInspector] protected VariableReference _worldPositionRef = new VariableReference();
        [SerializeField, HideInInspector] protected VariableReference _worldDirectionRef = new VariableReference();

        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            LinkIfEmpty(_screenPositionRef, screenPosition);
            LinkIfEmpty(_viewPositionRef, viewPosition);
            LinkIfEmpty(_worldPositionRef, worldPosition);
            LinkIfEmpty(_worldDirectionRef, worldDirection);
        }

        private static void LinkIfEmpty(VariableReference reference, Variable old)
        {
            if (reference.Variable == null && Variable.CanBeLinkedTo(old))
            {
                reference.Variable = old;
            }
        }


#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.GetMousePosition)successor;
            next._screenPosition = _screenPositionRef;
            next._viewPosition = _viewPositionRef;
            next._worldPosition = _worldPositionRef;
            next._worldDirection = _worldDirectionRef;
        }
#endif
    }
}
