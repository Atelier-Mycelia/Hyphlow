using AtMycelia.Amanita;
using System;
using UnityEngine;
using GetSet = AtMycelia.Hyphlow.BaseVariableProperty.GetSet;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// What the Property Hyphommands share: moving a value between a variable and a property of
    /// a target, which can be given directly or through a variable.
    /// Successor to <see cref="BaseInOutProperty"/>.
    /// </summary>
    [Serializable]
    public abstract class InOutPropertyHyphommand : Hyphommand
    {
        [SerializeField] protected internal GetSet _getOrSet = GetSet.Get;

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
            base.OnEnter();
            string error = GetConfigError() ?? GetEmptyTargetError();
            if (error != null)
            {
                _logMessage = $"{LocationIdentifier}: {error}";
                Debug.LogError(_logMessage);
            }
            else if (_getOrSet == GetSet.Get)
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
            if (!target.RepresentingVar && UnityNull.IsNullOrDestroyed(target.BoxedValue))
            {
                return $"No {TargetTypeName} set";
            }

            IVariable inOut = InOutRef.Variable;
            if (inOut == null)
            {
                return "No variable set to push or pull data to or from";
            }

            if (_getOrSet == GetSet.Set && IsReadOnly)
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
            return UnityNull.IsNullOrDestroyed(target.BoxedValue) ?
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
            return _getOrSet == GetSet.Get ?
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
    }
}
