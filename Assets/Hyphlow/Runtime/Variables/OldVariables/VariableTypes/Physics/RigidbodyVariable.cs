using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Rigidbody variable type.
    /// </summary>
    [VariableInfo("Physics/ThreeD", "Rigidbody", typeof(Rigidbody))]
    [AddComponentMenu("")]
    [System.Serializable]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class RigidbodyVariable : VariableBase<UnityEngine.Rigidbody>
    { }

}