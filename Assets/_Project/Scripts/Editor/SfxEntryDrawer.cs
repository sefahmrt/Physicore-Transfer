#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(AudioManager.SfxEntry))]
public class SfxEntryDrawer : PropertyDrawer
{
    private const float Spacing = 2f;

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (!property.isExpanded)
        {
            return EditorGUIUtility.singleLineHeight;
        }

        float height = EditorGUIUtility.singleLineHeight + Spacing;
        height += GetChildHeight(property, "id");
        height += GetChildHeight(property, "clips");
        height += GetChildHeight(property, "volume");
        height += GetChildHeight(property, "pitchMin");
        height += GetChildHeight(property, "pitchMax");
        return height;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        GUIContent customLabel = new GUIContent(BuildEntryTitle(property, label.text));
        Rect foldoutRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        property.isExpanded = EditorGUI.Foldout(foldoutRect, property.isExpanded, customLabel, true);

        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;
            float y = position.y + EditorGUIUtility.singleLineHeight + Spacing;
            y = DrawChild(position.x, y, position.width, property, "id");
            y = DrawChild(position.x, y, position.width, property, "clips");
            y = DrawChild(position.x, y, position.width, property, "volume");
            y = DrawChild(position.x, y, position.width, property, "pitchMin");
            DrawChild(position.x, y, position.width, property, "pitchMax");
            EditorGUI.indentLevel--;
        }

        EditorGUI.EndProperty();
    }

    private static string BuildEntryTitle(SerializedProperty property, string fallback)
    {
        SerializedProperty idProp = property.FindPropertyRelative("id");
        if (idProp != null && idProp.propertyType == SerializedPropertyType.Enum)
        {
            int idx = idProp.enumValueIndex;
            if (idx >= 0 && idx < idProp.enumDisplayNames.Length)
            {
                return idProp.enumDisplayNames[idx];
            }
        }

        return fallback;
    }

    private static float GetChildHeight(SerializedProperty parent, string childName)
    {
        SerializedProperty child = parent.FindPropertyRelative(childName);
        if (child == null)
        {
            return 0f;
        }

        return EditorGUI.GetPropertyHeight(child, true) + Spacing;
    }

    private static float DrawChild(float x, float y, float width, SerializedProperty parent, string childName)
    {
        SerializedProperty child = parent.FindPropertyRelative(childName);
        if (child == null)
        {
            return y;
        }

        float h = EditorGUI.GetPropertyHeight(child, true);
        EditorGUI.PropertyField(new Rect(x, y, width, h), child, true);
        return y + h + Spacing;
    }
}
#endif
