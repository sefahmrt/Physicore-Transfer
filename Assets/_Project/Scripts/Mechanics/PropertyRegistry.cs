using System.Collections.Generic;

public static class PropertyRegistry
{
    private static readonly Dictionary<ObjectPropertyType, PropertyDefinition> Definitions =
        new Dictionary<ObjectPropertyType, PropertyDefinition>();

    public static void Register(PropertyDefinition definition)
    {
        if (definition == null || definition.propertyType == ObjectPropertyType.None)
        {
            return;
        }

        Definitions[definition.propertyType] = definition;
    }

    public static void RegisterRange(PropertyDefinition[] definitions)
    {
        if (definitions == null)
        {
            return;
        }

        for (int i = 0; i < definitions.Length; i++)
        {
            Register(definitions[i]);
        }
    }

    public static PropertyDefinition Resolve(ObjectPropertyType propertyType)
    {
        if (propertyType == ObjectPropertyType.None)
        {
            return null;
        }

        Definitions.TryGetValue(propertyType, out PropertyDefinition definition);
        return definition;
    }
}
