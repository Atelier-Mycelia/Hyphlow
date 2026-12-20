using System.Collections.Generic;
using System.Text;
using UnityEngine;

using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace AtMycelia.Hyphlow
{
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public abstract class VariableCondition : Condition, ISerializationCallbackReceiver
    {
        public enum AnyOrAll
        {
            AnyOf_OR, // Use as a chain of ORs
            AllOf_AND, // Use as a chain of ANDs
        }

        [Tooltip("Selecting AnyOf will result in true if at least one of the conditions is true. Selecting AllOF will result in true only when all the conditions are true.")]
        [SerializeField]
        [FormerlySerializedAs("anyOrAllConditions")]
        protected AnyOrAll _anyOrAllConditions;

        [SerializeField]
        [FormerlySerializedAs("conditions")]
        protected List<ConditionExpression> _conditions = new List<ConditionExpression>();

        [HideInInspector]
        [FormerlySerializedAs("compareOperator")]
        [SerializeField] protected CompareOperator _compareOperator;

        [HideInInspector]
        [FormerlySerializedAs("anyVar")]
        [SerializeField] protected AnyVariableAndDataPair _anyVar;

        /// <summary>
        /// Called when the script is loaded or a value is changed in the
        /// inspector (Called in the editor only).
        /// </summary>
        protected override void OnValidate()
        {
            base.OnValidate();

            _conditions ??= new List<ConditionExpression>();

            if (_conditions.Count == 0)
            {
                _conditions.Add(new ConditionExpression());
            }

            ConditionExpression.SeparateSharedData(_conditions);
        }

        protected override bool EvaluateCondition()
        {
            if (_conditions == null || _conditions.Count == 0)
            {
                return false;
            }

            bool resultAny = false, resultAll = true;
            foreach (ConditionExpression condition in _conditions)
            {
                bool curResult = false;
                if (condition.AnyVar == null)
                {
                    resultAll &= curResult;
                    resultAny |= curResult;
                    continue;
                }
                condition.AnyVar.Compare(condition.CompareOperator, ref curResult);
                resultAll &= curResult;
                resultAny |= curResult;
            }

            if (_anyOrAllConditions == AnyOrAll.AnyOf_OR) return resultAny;

            return resultAll;
        }

        protected override bool HasNeededProperties()
        {
            if (_conditions == null || _conditions.Count == 0)
            {
                return false;
            }

            foreach (ConditionExpression condition in _conditions)
            {
                if (condition.AnyVar == null || condition.AnyVar.LhsVariable == null)
                {
                    return false;
                }
            }
            return true;
        }
        
        public override string GetSummary()
        {
            if (!this.HasNeededProperties())
            {
                return "Error: No variable selected";
            }

            string connector = "";
            if (_anyOrAllConditions == AnyOrAll.AnyOf_OR)
            {
                connector = " <b>OR</b> ";
            }
            else
            {
                connector = " <b>AND</b> ";
            }

            StringBuilder summary = new StringBuilder("");
            for (int i = 0; i < _conditions.Count; i++)
            {
                var currentCond = _conditions[i];
                var anyVar = currentCond.AnyVar;
                var lhsVar = anyVar.LhsVariable;
                string lhsVarStr = lhsVar != null ? lhsVar.Key : "null";
                if (lhsVar != null && UnityNull.IsAlive(lhsVar.Owner) &&
                    !ReferenceEquals(lhsVar.Owner, GetFlowchart()))
                {
                    lhsVarStr = lhsVar.Owner.Name + "." + lhsVarStr;
                }

                string opDesc = VariableUtil.GetCompareOperatorDescription(currentCond.CompareOperator);
                string whatToAppend = $"{lhsVarStr} {opDesc} {anyVar.GetDataDescription()}";
                summary.Append(whatToAppend);

                if (i < _conditions.Count - 1)
                {
                    summary.Append(connector);
                }
            }
            return summary.ToString();
        }

        public override bool HasReference(IVariable variable)
        {
            return _anyVar.HasReference(variable);
        }

        #region Editor caches
#if UNITY_EDITOR
        protected override void RefreshVariableCache()
        {
            base.RefreshVariableCache();

            if (_conditions != null)
            {
                foreach (var item in _conditions)
                {
                    item.AnyVar.RefreshVariableCacheHelper(GetFlowchart(), ref _referencedVariables);
                }
            }
        }
#endif
        #endregion Editor caches

        #region Backwards compat

        [Tooltip("Variable to use in expression")]
        [VariableProperty]
        [SerializeField] [FormerlySerializedAs("variable")]
protected Variable variable;

        [Tooltip("Boolean value to compare against")]
        [SerializeField] [FormerlySerializedAs("booleanData")]
protected BooleanData booleanData;

        [Tooltip("Integer value to compare against")]
        [SerializeField] [FormerlySerializedAs("integerData")]
protected IntegerData integerData;

        [Tooltip("Float value to compare against")]
        [SerializeField] [FormerlySerializedAs("floatData")]
protected FloatData floatData;

        [Tooltip("String value to compare against")]
        [SerializeField] [FormerlySerializedAs("stringData")]
protected StringDataMulti stringData;

        [Tooltip("Animator value to compare against")]
        [SerializeField] [FormerlySerializedAs("animatorData")]
protected AnimatorData animatorData;

        [Tooltip("AudioSource value to compare against")]
        [SerializeField] [FormerlySerializedAs("audioSourceData")]
protected AudioSourceData audioSourceData;

        [Tooltip("Color value to compare against")]
        [SerializeField] [FormerlySerializedAs("colorData")]
protected ColorData colorData;

        [Tooltip("GameObject value to compare against")]
        [SerializeField] [FormerlySerializedAs("gameObjectData")]
protected GameObjectData gameObjectData;

        [Tooltip("Material value to compare against")]
        [SerializeField] [FormerlySerializedAs("materialData")]
protected MaterialData materialData;

        [Tooltip("Object value to compare against")]
        [SerializeField] [FormerlySerializedAs("objectData")]
protected ObjectData objectData;

        [Tooltip("Sprite value to compare against")]
        [SerializeField] [FormerlySerializedAs("spriteData")]
protected SpriteData spriteData;

        [Tooltip("Texture value to compare against")]
        [SerializeField] [FormerlySerializedAs("textureData")]
protected TextureData textureData;

        [Tooltip("Transform value to compare against")]
        [SerializeField] [FormerlySerializedAs("transformData")]
protected TransformData transformData;

        [Tooltip("Vector2 value to compare against")]
        [SerializeField] [FormerlySerializedAs("vector2Data")]
protected Vector2Data vector2Data;

        [Tooltip("Vector3 value to compare against")]
        [SerializeField] [FormerlySerializedAs("vector3Data")]
protected Vector3Data vector3Data;

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this == null) return; // In case the object was deleted before the delayed call
                _anyVar?.Refresh();
            };
#endif
        }

        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            if (Application.isPlaying)
            {
                return;
            }

            // This can run before the pair's own queued move, which it depends on
            _anyVar?.Refresh();
            if (Variable.CanBeLinkedTo(variable))
            {
                _anyVar ??= new AnyVariableAndDataPair();
                _anyVar.LhsVariable = variable;
                // ^This should immediately update the var data
                variable = null;
            }

            // just checking for anyVar != null fails here. Is any var being reintilaized somewhere?

            // Until its variable can be linked to, the old condition has to stay as it is
            bool variableWaiting = variable != null;
            if (!variableWaiting && _anyVar != null && _anyVar.LhsVariable != null)
            {
                // Validating while loading may have put an empty placeholder in the list,
                // which would then be evaluated along with the real condition
                _conditions.RemoveAll(existing => existing.AnyVar?.LhsVariable == null);
                _conditions.Add(new ConditionExpression(_compareOperator, _anyVar));

                _anyVar = null;
                variable = null;
            }
        }

        #endregion backwards compat

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (VariableConditionHyphommand)successor;
            next._anyOrAllConditions = (VariableConditionHyphommand.AnyOrAll)(int)_anyOrAllConditions;
            next._conditions = _conditions;
        }
#endif
    }
}