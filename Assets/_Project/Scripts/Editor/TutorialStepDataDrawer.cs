#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(TutorialPanelController.TutorialStepData))]
public class TutorialStepDataDrawer : PropertyDrawer
{
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (!property.isExpanded)
        {
            return EditorGUIUtility.singleLineHeight;
        }

        float height = EditorGUIUtility.singleLineHeight + 4f;
        height += GetFieldHeight(property, "titleTr");
        height += GetFieldHeight(property, "titleEn");
        height += GetFieldHeight(property, "instructionTr");
        height += GetFieldHeight(property, "instructionEn");
        height += GetFieldHeight(property, "triggerType");

        SerializedProperty triggerProp = property.FindPropertyRelative("triggerType");
        if (triggerProp != null)
        {
            var triggerType = (TutorialPanelController.TutorialTriggerType)triggerProp.enumValueIndex;
            if (triggerType == TutorialPanelController.TutorialTriggerType.ActivatePressurePlate)
            {
                height += GetFieldHeight(property, "targetPressurePlate");
            }
            else if (triggerType == TutorialPanelController.TutorialTriggerType.ManualTrigger)
            {
                height += GetFieldHeight(property, "targetManualTrigger");
            }
        }

        return height;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        Rect foldoutRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        property.isExpanded = EditorGUI.Foldout(foldoutRect, property.isExpanded, label, true);

        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;
            float y = position.y + EditorGUIUtility.singleLineHeight + 2f;

            y = DrawField(position.x, y, position.width, property, "titleTr");
            y = DrawField(position.x, y, position.width, property, "titleEn");
            y = DrawField(position.x, y, position.width, property, "instructionTr");
            y = DrawField(position.x, y, position.width, property, "instructionEn");
            y = DrawField(position.x, y, position.width, property, "triggerType");

            SerializedProperty triggerProp = property.FindPropertyRelative("triggerType");
            if (triggerProp != null)
            {
                var triggerType = (TutorialPanelController.TutorialTriggerType)triggerProp.enumValueIndex;
                if (triggerType == TutorialPanelController.TutorialTriggerType.ActivatePressurePlate)
                {
                    DrawField(position.x, y, position.width, property, "targetPressurePlate");
                }
                else if (triggerType == TutorialPanelController.TutorialTriggerType.ManualTrigger)
                {
                    DrawField(position.x, y, position.width, property, "targetManualTrigger");
                }
            }

            EditorGUI.indentLevel--;
        }

        EditorGUI.EndProperty();
    }

    private static float GetFieldHeight(SerializedProperty parent, string name)
    {
        SerializedProperty prop = parent.FindPropertyRelative(name);
        return prop != null ? EditorGUI.GetPropertyHeight(prop, true) + 2f : 0f;
    }

    private static float DrawField(float x, float y, float width, SerializedProperty parent, string name)
    {
        SerializedProperty prop = parent.FindPropertyRelative(name);
        if (prop == null)
        {
            return y;
        }

        float h = EditorGUI.GetPropertyHeight(prop, true);
        EditorGUI.PropertyField(new Rect(x, y, width, h), prop, true);
        return y + h + 2f;
    }
}
#endif
