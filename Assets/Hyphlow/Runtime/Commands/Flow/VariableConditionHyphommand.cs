using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Base for Ifs that compare variables. The plain C# counterpart of <see cref="VariableCondition"/>.
    /// </summary>
    [Serializable]
    public abstract class VariableConditionHyphommand : ConditionHyphommand
    {
        public enum AnyOrAll
        {
            AnyOf_OR, // Use as a chain of ORs
            AllOf_AND, // Use as a chain of ANDs
        }

        [Tooltip("Selecting AnyOf will result in true if at least one of the conditions is true. Selecting AllOF will result in true only when all the conditions are true.")]
        [SerializeField] protected internal AnyOrAll _anyOrAllConditions;

        [SerializeField]
        protected internal List<ConditionExpression> _conditions = new List<ConditionExpression>
        {
            new ConditionExpression()
        };

        public override void Validate()
        {
            base.Validate();
            ConditionExpression.SeparateSharedData(_conditions);
        }

        public override void Refresh()
        {
            base.Refresh();
            if (_conditions == null)
            {
                return;
            }

            foreach (ConditionExpression condition in _conditions)
            {
                condition.AnyVar?.Refresh();
            }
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
                // A condition that can't be compared counts as false
                bool curResult = false;
                condition.AnyVar?.Compare(condition.CompareOperator, ref curResult);
                resultAll &= curResult;
                resultAny |= curResult;
            }

            return _anyOrAllConditions == AnyOrAll.AnyOf_OR ?
                resultAny :
                resultAll;
        }

        protected override bool HasNeededProperties()
        {
            if (_conditions == null || _conditions.Count == 0)
            {
                return false;
            }

            foreach (ConditionExpression condition in _conditions)
            {
                AnyVariableAndDataPair anyVar = condition.AnyVar;
                bool isValid = anyVar != null && anyVar.LhsVariable != null;
                if (!isValid)
                {
                    return false;
                }
            }
            return true;
        }

        public override string GetSummary()
        {
            if (!HasNeededProperties())
            {
                return "Error: No variable selected";
            }

            string connector = _anyOrAllConditions == AnyOrAll.AnyOf_OR ?
                " <b>OR</b> " :
                " <b>AND</b> ";

            _summaryBuilder.Clear();
            for (int i = 0; i < _conditions.Count; i++)
            {
                ConditionExpression current = _conditions[i];
                AnyVariableAndDataPair anyVar = current.AnyVar;
                IVariable lhsVar = anyVar.LhsVariable;
                string lhsVarStr = lhsVar.Key;

                var lhsOwner = lhsVar.Owner;
                bool validOwner = UnityNull.IsAlive(lhsOwner);
                bool ownerIsOurFc = ReferenceEquals(lhsOwner, GetFlowchart());
                if (validOwner && !ownerIsOurFc)
                {
                    lhsVarStr = $"{lhsVar.Owner.Name}.{lhsVarStr}";
                    // ^To make it clear which other owner it belongs to
                }

                string opDesc = VariableUtil.GetCompareOperatorDescription(current.CompareOperator);
                string varDataDesc = anyVar.GetDataDescription();
                _summaryBuilder.Append($"{lhsVarStr} {opDesc} {varDataDesc}");

                if (i < _conditions.Count - 1)
                {
                    _summaryBuilder.Append(connector);
                }
            }
            return _summaryBuilder.ToString();
        }

        private StringBuilder _summaryBuilder = new StringBuilder();

        public override bool HasReference(IVariable variable)
        {
            if (_conditions == null)
            {
                return false;
            }

            foreach (ConditionExpression conditionEl in _conditions)
            {
                if (conditionEl.AnyVar != null && conditionEl.AnyVar.HasReference(variable))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
