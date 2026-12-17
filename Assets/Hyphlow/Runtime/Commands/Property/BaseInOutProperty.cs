using UnityEngine;
using UnityEngine.Serialization;
using Type = System.Type;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// What the Property commands for values and assets (Color, Vector3, Material...) share:
    /// moving a value between a variable and a property of a target, which can be given
    /// directly or through a variable.
    /// </summary>
    public abstract class BaseInOutProperty : BaseVariableProperty
    {
        // Used to be the in/out field itself, which pointed straight at a legacy Variable
        // component. Each command declares the VariableReference that replaced it, since the
        // variable types it takes differ from command to command.
        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("inOutVar")]
        [FormerlySerializedAs("_inOutVar")]
        protected Variable _oldInOutVar;

        protected abstract VariableReference InOutRef { get; }
        protected abstract VariableData TargetData { get; }
        protected abstract string TargetTypeName { get; }
        protected abstract string PropertyName { get; }
        protected abstract Type PropertyType { get; }
        protected abstract bool IsReadOnly { get; }
        protected abstract object ReadProperty();

        /// <summary>
        /// A target that's a value (a Color, say) rather than an object has to be stored back
        /// in <see cref="TargetData"/> once changed.
        /// </summary>
        protected abstract void WriteProperty(object value);

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(TargetData);
        }

        public override void OnEnter()
        {
            string error = GetConfigError() ?? GetEmptyTargetError();
            if (error != null)
            {
                Debug.LogError($"{GetType().Name}: {error}", this);
            }
            else if (getOrSet == GetSet.Get)
            {
                IVariable output = InOutRef.Variable;
                output.BoxedValue = PropertyValueConversion.ConvertTo(ReadProperty(), output.ContentType);
            }
            else
            {
                WriteProperty(PropertyValueConversion.ConvertTo(InOutRef.Variable.BoxedValue,
                    PropertyType));
            }

            Continue();
        }

        // What's wrong with the setup itself, which the summary shows too
        private string GetConfigError()
        {
            VariableData target = TargetData;
            if (!target.RepresentingVar && target.BoxedValue == null)
            {
                return $"No {TargetTypeName} set";
            }

            IVariable inOut = InOutRef.Variable;
            if (inOut == null)
            {
                return "No variable set to push or pull data to or from";
            }

            if (getOrSet == GetSet.Set && IsReadOnly)
            {
                return $"{PropertyName} is read-only";
            }

            Type propertyType = PropertyType;
            if (!PropertyValueConversion.CanExchange(propertyType, inOut.ContentType))
            {
                return $"{PropertyName} needs a {propertyType.Name} variable, " +
                    $"not {inOut.ContentType.Name}";
            }

            return null;
        }

        // A target variable may well be empty until play: a Collision one only gets filled
        // when something collides
        private string GetEmptyTargetError()
        {
            VariableData target = TargetData;
            return target.BoxedValue == null ?
                $"{target.VarRef.Key} has no {TargetTypeName} in it" :
                null;
        }

        public override string GetSummary()
        {
            string error = GetConfigError();
            if (error != null)
            {
                return $"Error: {error}";
            }

            string target = TargetData.GetDescription();
            string varKey = InOutRef.Variable.Key;
            return getOrSet == GetSet.Get ?
                $"Get {PropertyName} from {target} & put into {varKey}" :
                $"Set {PropertyName} of {target} to {varKey}";
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(TargetData.VarRef, variable) ||
                ReferenceEquals(InOutRef.Variable, variable);
        }

        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();

            if (Variable.CanBeLinkedTo(_oldInOutVar))
            {
                VariableReference inOut = InOutRef;
                inOut.Variable = _oldInOutVar;
                // Fungus-era variables may not have recorded their Flowchart yet
                if (inOut.VarOwner == null)
                {
                    inOut.VarOwner = _oldInOutVar.GetFlowchart();
                }
                _oldInOutVar = null;
            }
        }

        /// <summary>
        /// For the commands whose target used to be a legacy Variable component too: moves
        /// it into <see cref="TargetData"/>, once it can be linked to.
        /// </summary>
        protected void CarryOldTarget<TVariable>(ref TVariable oldTarget) where TVariable : Variable
        {
            if (!Variable.CanBeLinkedTo(oldTarget))
            {
                return;
            }

            VariableData target = TargetData;
            target.VarRef = oldTarget;
            if (target.VarOwner == null)
            {
                target.VarOwner = oldTarget.GetFlowchart();
            }
            oldTarget = null;
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            ((AtMycelia.Hyphlow.InOutPropertyHyphommand)successor)._getOrSet = getOrSet;
        }
#endif
    }
}
