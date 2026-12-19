using UnityEngine.Serialization;
using AtMycelia.Events;
using UnityEngine;
using UnityCollision = UnityEngine.Collision;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// The block will execute when a 3d physics collision matching some basic conditions is met. 
    /// </summary>
    [EventHandlerInfo("MonoBehaviour",
                      "Collision",
                      "The block will execute when a 2d or 3d physics collision matching some basic conditions is met.",
                      showInMenu: false)]
    [AddComponentMenu("")]
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Collision))]
    public class Collision : BasePhysicsEventHandler
    {
        [Tooltip("Optional variable to store the collision that caused the collision to occur.")]
        [ContentTypeConstraint(typeof(UnityCollision), typeof(Collision2D))]
        [SerializeField] protected VariableReference _collisionVar = new VariableReference();

        #region ThreeD

        protected override void OnCollisionEnterResponse(UnityCollision col)
        {
            ProcessCollision(PhysicsMessageType.Enter, col);
        }

        protected override void OnCollisionStayResponse(UnityCollision col)
        {
            ProcessCollision(PhysicsMessageType.Stay, col);
        }

        protected override void OnCollisionExitResponse(UnityCollision col)
        {
            ProcessCollision(PhysicsMessageType.Exit, col);
        }

        protected void ProcessCollision(PhysicsMessageType from, UnityCollision other)
        {
            bool rightMessageType = (from & FireOn) != 0;
            string tagToUse = other.collider != null ? 
                other.collider.tag : 
                other.gameObject.tag;
            if (rightMessageType && _tagFilter.PassesFilter(tagToUse))
            {
                UpdateCollisionVar(other);
                ExecuteBlock();
            }
        }

        #endregion

        #region TwoD

        protected override void OnCollisionEnterTwoDResponse(Collision2D col)
        {
            ProcessCollision(PhysicsMessageType.Enter, col);
        }

        protected override void OnCollisionStayTwoDResponse(Collision2D col)
        {
            ProcessCollision(PhysicsMessageType.Stay, col);
        }

        protected override void OnCollisionExitTwoDResponse(Collision2D col)
        {
            ProcessCollision(PhysicsMessageType.Exit, col);
        }

        protected void ProcessCollision(PhysicsMessageType from, Collision2D other)
        {
            bool rightMessageType = (from & FireOn) != 0;
            string tagToUse = other.collider != null ?
                other.collider.tag :
                other.gameObject.tag;
            if (rightMessageType && _tagFilter.PassesFilter(tagToUse))
            {
                UpdateCollisionVar(other);
                ExecuteBlock();
            }
        }

        #endregion

        protected virtual void UpdateCollisionVar(object col)
        {
            bool weHaveVar = _collisionVar != null && _collisionVar.Variable != null;
            if (!weHaveVar)
            {
                return;
            }

            IVariable var = _collisionVar.Variable;
            bool canAssignValue = var.ContentType.IsAssignableFrom(col.GetType());
            if (!canAssignValue)
            {
                return;
            }

            _collisionVar.SetValue(col);
        }

        protected override void AttachNotifierToRightObject()
        {
            GameObject toAttachTo = this.gameObject;

            if (_toWatch != null && _toWatch.Value != null)
            {
                toAttachTo = _toWatch.Value;
            }

            _notifier = toAttachTo.GetOrAddComponent<PhysicsEventNotifier>();
        }

        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            if (Variable.CanBeLinkedTo(collisionVar))
            {
                _collisionVar.Variable = collisionVar;
                collisionVar = null;
            }
        }


        [SerializeField] [HideInInspector] [FormerlySerializedAs("collisionVar")]
protected CollisionVariable collisionVar;

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphandler successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.Collision)successor;
            next._output = _collisionVar;
            if (collisionVar != null)
            {
                WarnAboutUnlinkable(collisionVar);
            }
        }
#endif
    }
}