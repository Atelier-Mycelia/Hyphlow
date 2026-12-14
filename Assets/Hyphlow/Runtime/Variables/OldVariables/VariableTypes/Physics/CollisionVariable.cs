using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Collision variable type.
    /// </summary>
    [VariableInfo("Physics/ThreeD", "Collision", typeof(UnityEngine.Collision), IsPreviewedOnly = true)]
    [AddComponentMenu("")]
    [System.Serializable]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class CollisionVariable : VariableBase<UnityEngine.Collision>
    { }

    [System.Serializable]
    [VariableData(typeof(UnityEngine.Collision), typeof(CollisionVariable))]
    public class CollisionData : VariableData<UnityEngine.Collision>
    {
        public CollisionData() : base(default) { }

        public CollisionData(UnityEngine.Collision startVal) : base(startVal)
        {
        }


    }
}