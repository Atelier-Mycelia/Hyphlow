using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Goes on an <see cref="AnyVariableAndDataPair"/> field that an operation is done with,
    /// like Set Variable's. Its drawer shows the variable, the operations that variable
    /// supports (picked into the sibling field named here), and the value to use.
    /// </summary>
    public sealed class VariableOperationAttribute : PropertyAttribute
    {
        public VariableOperationAttribute(string operatorField)
        {
            OperatorField = operatorField;
        }

        /// <summary>
        /// The name of the <see cref="SetOperator"/> field next to the one with this attribute.
        /// </summary>
        public string OperatorField { get; }
    }
}
