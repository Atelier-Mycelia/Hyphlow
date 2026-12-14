using UnityEngine;
using UnityEngine.UIElements;
using UiLabel = UnityEngine.UIElements.Label;

namespace AtMycelia.Hyphlow.EditorExt
{
    /// <summary>
    /// Edited as Euler angles, since a quaternion's own components mean little to people.
    /// </summary>
    [RowVisualHandler(menuName: "Physics",
        contentType: typeof(Quaternion),
        typeDisplayName: "Quaternion",
        pathToTemplate: "Editor/Uxml/VarRows/Physics/QuaternionVariableRow")]
    public class QuaternionRowVisualHandler : RowVisualHandler<Quaternion>
    {
        protected override void BuildValueEditor(VisualElement valueField)
        {
            _anglesField = valueField as Vector3Field;
            if (_anglesField == null)
            {
                Debug.LogError($"{nameof(QuaternionRowVisualHandler)} needs the ValueField in its " +
                    $"UXML template to be a Vector3Field.");
                return;
            }

            _anglesField.RegisterValueChangedCallback(
                evt => ReportValueEdited(Quaternion.Euler(evt.newValue)));
        }

        protected override void BindValue(IVariable variable)
        {
            Quaternion rotation = QuaternionMuscariable.ToRotation(variable.BoxedValue);

            // Many angle triplets give the same rotation. Leave what was typed (-90, say)
            // rather than rewriting it as Unity's equivalent (270).
            bool alreadyShown = Quaternion.Angle(Quaternion.Euler(_anglesField.value), rotation) == 0f;
            if (!alreadyShown)
            {
                _anglesField.SetValueWithoutNotify(rotation.eulerAngles);
            }
        }

        public override void Dispose()
        {
            base.Dispose();
            _anglesField = null;
        }

        private Vector3Field _anglesField;
    }

    [RowVisualHandler(menuName: "Physics",
        contentType: typeof(Collider2D),
        typeDisplayName: "ColliderTwoD",
        pathToTemplate: "Editor/Uxml/VarRows/Physics/ColliderTwoDVariableRow")]
    public class ColliderTwoDRowVisualHandler : RowVisualHandler<Collider2D>
    {
    }

    [RowVisualHandler(menuName: "Physics",
        contentType: typeof(Collider), 
        typeDisplayName: "ColliderThreeD",
        pathToTemplate: "Editor/Uxml/VarRows/Physics/ColliderThreeDVariableRow")]
    public class ColliderThreeDRowVisualHandler : RowVisualHandler<Collider>
    {
    }

    [RowVisualHandler(menuName: "Physics",
        contentType: typeof(Rigidbody2D),
        typeDisplayName: "RigidbodyTwoD",
        pathToTemplate: "Editor/Uxml/VarRows/Physics/RigidbodyTwoDVariableRow")]
    public class RigidbodyTwoDRowVisualHandler : RowVisualHandler<Rigidbody2D>
    {
    }

    [RowVisualHandler(menuName: "Physics",
        contentType: typeof(Rigidbody),
        typeDisplayName: "RigidbodyThreeD",
        pathToTemplate: "Editor/Uxml/VarRows/Physics/RigidbodyThreeDVariableRow")]
    public class RigidbodyThreeDRowVisualHandler : RowVisualHandler<Rigidbody>
    {
    }

    [RowVisualHandler(menuName: "Physics",
        contentType: typeof(UnityEngine.Collision),
        typeDisplayName: "CollisionThreeD",
        pathToTemplate: "Editor/Uxml/VarRows/Physics/CollisionThreeDVariableRow")]
    public class CollisionThreeDRowVisualHandler : RuntimeOnlyRowVisualHandler<UnityEngine.Collision>
    {
    }

    [RowVisualHandler(menuName: "Physics",
        contentType: typeof(Collision2D),
        typeDisplayName: "CollisionTwoD",
        pathToTemplate: "Editor/Uxml/VarRows/Physics/CollisionTwoDVariableRow")]
    public class CollisionTwoDRowVisualHandler : RuntimeOnlyRowVisualHandler<Collision2D>
    {
    }

    [RowVisualHandler(menuName: "Physics",
        contentType: typeof(ControllerColliderHit),
        typeDisplayName: "ControllerColliderHit",
        pathToTemplate: "Editor/Uxml/VarRows/Physics/ControllerColliderHitVariableRow")]
    public class ControllerColliderHitRowVisualHandler : RuntimeOnlyRowVisualHandler<ControllerColliderHit>
    {
    }

    /// <summary>
    /// For values only the physics engine makes, while the game runs. Their ValueField is a
    /// Label saying whether the variable holds one yet.
    /// </summary>
    public abstract class RuntimeOnlyRowVisualHandler<TVarContentType> : RowVisualHandler<TVarContentType>
    {
        protected override void BuildValueEditor(VisualElement valueField)
        {
            _valueLabel = valueField as UiLabel;
            if (_valueLabel == null)
            {
                Debug.LogError($"{GetType().Name} needs the ValueField in its UXML template to be a Label.");
            }
        }

        protected override void BindValue(IVariable variable)
        {
            if (_valueLabel != null)
            {
                _valueLabel.text = variable.BoxedValue == null ?
                    "Set at runtime" :
                    $"Holds a {_varContentType.Name}";
            }
        }

        public override void Dispose()
        {
            base.Dispose();
            _valueLabel = null;
        }

        private UiLabel _valueLabel;
    }
}