using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Convert fungus vec3 to vec2
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Vector3ToVector2))]
    [CommandInfo("Vector3",
                 "ToVector2",
                 "Convert Hyphlow Vector3 to Hyphlow Vector2", VisibleToUser = false)]
    [AddComponentMenu("")]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Vector3ToVector2 : Command
    {
        [SerializeField]
        [ContentTypeConstraint(typeof(Vector3))]
        protected VariableReference _vecThree = new VariableReference();

        [SerializeField]
        [ContentTypeConstraint(typeof(Vector2))]
        protected VariableReference _vecTwo = new VariableReference();

        public override void OnEnter()
        {
            var valToSet = _vecThree.GetValue<Vector3>();
            _vecTwo.SetValue(valToSet);
            Continue();
        }

        public override string GetSummary()
        {
            string result;
            if (_vecThree.Variable != null && _vecTwo.Variable != null)
            {
                result = "Converting " + _vecThree.VarKey + " to " + _vecTwo.VarKey;
            }
            else
            {
                result = "Error: variables not set";
            }

            return result;
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            if (ReferenceEquals(variable, _vecThree.Variable) || 
                ReferenceEquals(variable, _vecTwo.Variable))
                return true;

            return false;
        }

        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            _oldVecThree?.CarryLegacyData();
            _oldVecTwo?.CarryLegacyData();

            if (_oldVecThree != null && !_oldVecThree.HasWaitingLegacyLink)
            {
                if (_vecThree.Variable == null && _oldVecThree.VarRef != null)
                {
                    _vecThree.Variable = _oldVecThree.VarRef;
                }

                _oldVecThree = null;
            }

            if (_oldVecTwo != null && !_oldVecTwo.HasWaitingLegacyLink)
            {
                if (_vecTwo.Variable == null && _oldVecTwo.VarRef != null)
                {
                    _vecTwo.Variable = _oldVecTwo.VarRef;
                }

                _oldVecTwo = null;
            }
        }

        [SerializeField]
        [FormerlySerializedAs("vec3")]
        [FormerlySerializedAs("_vec3")]
        [HideInInspector]
        protected Vector3Data _oldVecThree;

        [SerializeField]
        [FormerlySerializedAs("vec2")]
        [FormerlySerializedAs("_vec2")]
        [HideInInspector]
        protected Vector2Data _oldVecTwo;

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.Vector3ToVector2)successor;
            next._vecThree = _vecThree;
            next._vecTwo = _vecTwo;
        }
#endif
    }
}
