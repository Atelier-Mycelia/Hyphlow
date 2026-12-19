using UnityEngine;
using UnityEngine.Serialization;
using Type = System.Type;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// What the Rigidbody property commands share: moving a value between a variable
    /// and a property of some physics body.
    /// </summary>
    public abstract class BaseRigidbodyProperty : BaseVariableProperty
    {
        [Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
        [SerializeField]
        [ContentTypeConstraint(typeof(float), typeof(int), typeof(bool),
            typeof(Vector2), typeof(Vector3), typeof(Quaternion))]
        protected VariableReference _inOutVar = new VariableReference();

        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("inOutVar")]
        protected Variable _oldInOutVar;

        protected abstract Component Target { get; }
        protected abstract string TargetTypeName { get; }

        /// <summary>
        /// Null when the target is set directly instead of through a variable.
        /// </summary>
        protected abstract IVariable TargetVar { get; }

        protected abstract string PropertyName { get; }
        protected abstract Type PropertyType { get; }
        protected abstract bool IsReadOnly { get; }
        protected abstract object ReadProperty();
        protected abstract void WriteProperty(object value);

        public override void OnEnter()
        {
            string error = GetConfigError();
            if (error != null)
            {
                Debug.LogError($"{GetType().Name}: {error}", this);
            }
            else if (getOrSet == GetSet.Get)
            {
                IVariable output = _inOutVar.Variable;
                output.BoxedValue = PropertyValueConversion.ConvertTo(ReadProperty(), output.ContentType);
            }
            else
            {
                WriteProperty(PropertyValueConversion.ConvertTo(_inOutVar.Variable.BoxedValue,
                    PropertyType));
            }

            Continue();
        }

        private string GetConfigError()
        {
            if (Target == null)
            {
                return $"No {TargetTypeName} set";
            }

            IVariable inOut = _inOutVar.Variable;
            if (inOut == null)
            {
                return "No variable set to push or pull data to or from";
            }

            if (getOrSet == GetSet.Set && IsReadOnly)
            {
                return $"{DisplayName} is read-only";
            }

            Type propertyType = PropertyType;
            if (!PropertyValueConversion.CanExchange(propertyType, inOut.ContentType))
            {
                return $"{DisplayName} needs a {propertyType.Name} variable, " +
                    $"not {inOut.ContentType.Name}";
            }

            return null;
        }

        // The summary and errors should use the same names as the dropdown
        private string DisplayName
        {
            get
            {
                string name = PropertyName;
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

        public override string GetSummary()
        {
            string error = GetConfigError();
            if (error != null)
            {
                return $"Error: {error}";
            }

            IVariable targetVar = TargetVar;
            string target = targetVar != null ?
                targetVar.Key :
                Target.name;
            string varKey = _inOutVar.Variable.Key;
            return getOrSet == GetSet.Get ?
                $"Get {DisplayName} from {target} & put into {varKey}" :
                $"Set {DisplayName} of {target} to {varKey}";
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Physics;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(TargetVar, variable) ||
                ReferenceEquals(_inOutVar.Variable, variable);
        }

        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();

            if (Variable.CanBeLinkedTo(_oldInOutVar))
            {
                _inOutVar.Variable = _oldInOutVar;
                // Fungus-era variables may not have recorded their Flowchart yet
                if (_inOutVar.VarOwner == null)
                {
                    _inOutVar.VarOwner = _oldInOutVar.GetFlowchart();
                }
                _oldInOutVar = null;
            }
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.RigidbodyPropertyHyphommand)successor;
            next._getOrSet = getOrSet;
            next._inOutRef = _inOutVar;
        }
#endif
    }
}
