using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// What the Rigidbody Property Hyphommands share.
    /// Successor to <see cref="BaseRigidbodyProperty"/>.
    /// </summary>
    [Serializable]
    public abstract class RigidbodyPropertyHyphommand : InOutPropertyHyphommand
    {
        [Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
        [SerializeField]
        [ContentTypeConstraint(typeof(float), typeof(int), typeof(bool),
            typeof(Vector2), typeof(Vector3), typeof(Quaternion))]
        protected internal VariableReference _inOutRef = new VariableReference();

        protected abstract string RawPropertyName { get; }

        protected override VariableReference InOutRef => _inOutRef;

        // The summary and errors should use the same names as the dropdown
        protected override string PropertyName
        {
            get
            {
                string name = RawPropertyName;
#if UNITY_6000_0_OR_NEWER
                if (name == "Drag")
                {
                    return "LinearDamping";
                }
                if (name == "AngularDrag")
                {
                    return "AngularDamping";
                }
#endif
                return name;
            }
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Physics;
        }
    }
}
