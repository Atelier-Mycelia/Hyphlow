using System.Collections.Generic;
using UnityEngine;

using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Class for a single condition. A list of this is used for multiple conditions.
    /// </summary>
    [System.Serializable]
    [ExecuteInEditMode]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class ConditionExpression
    {
        [SerializeField]
        [FormerlySerializedAs("compareOperator")]
        protected CompareOperator _compareOperator;
        
        [SerializeField]
        [FormerlySerializedAs("anyVar")]
        protected AnyVariableAndDataPair _anyVar;

        public virtual AnyVariableAndDataPair AnyVar { get { return _anyVar; } }
        public virtual CompareOperator CompareOperator { get { return _compareOperator; } }

        public ConditionExpression()
        {
        }

        public ConditionExpression(CompareOperator op, AnyVariableAndDataPair variablePair)
        {
            _compareOperator = op;
            _anyVar = variablePair;
        }

        /// <summary>
        /// Adding an element in the inspector copies the last one, leaving both sharing the same
        /// data, so that editing one edits the other. This gives each copy data of its own.
        /// </summary>
        internal static void SeparateSharedData(IList<ConditionExpression> conditions)
        {
            if (conditions == null)
            {
                return;
            }

            for (int i = 1; i < conditions.Count; i++)
            {
                AnyVariableData data = conditions[i]?.AnyVar?.Data;
                for (int j = 0; j < i; j++)
                {
                    data?.SeparateFrom(conditions[j]?.AnyVar?.Data);
                }
            }
        }
    }

}