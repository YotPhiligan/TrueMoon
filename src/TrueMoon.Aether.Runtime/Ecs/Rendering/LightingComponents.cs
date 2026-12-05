using TrueMoon.Aether.Ecs.Loading;
using TrueMoon.Aether.Ecs.Rendering;
using TrueMoon.Aether.Rendering;
using TrueMoon.Aether.Runtime.Ecs.Loading;
using TrueMoon.Aether.Scenes;

namespace TrueMoon.Aether.Runtime.Ecs.Rendering;

/// <summary>Scene schemas for lighting values. Registration has no GPU dependencies.</summary>
public static class LightingComponents
{
    /// <summary>Persistent singleton point light type.</summary>
    public static ComponentTypeId PointLightId { get; } = new(RenderContentProfile.Id("1104"));

    /// <summary>Point light with position supplied by the existing Transform component.</summary>
    public static ComponentSchema PointLightSchema { get; } = new(PointLightId, 1,
        [new("enabled", PropertyValueKind.Boolean, PropertyValue.From(true)), Number("intensity"),
         Number("colorR"), Number("colorG"), Number("colorB")], requiredTypes: [BuiltInComponents.TransformId]);

    /// <summary>Version two adds the optional direct shadow disk radius in world units.</summary>
    public static ComponentSchema PointLightSchemaV2 { get; } = new(PointLightId, 2,
        [.. PointLightSchema.Properties.Values, new("shadowRadius", PropertyValueKind.Number, PropertyValue.From(0d))],
        requiredTypes: [BuiltInComponents.TransformId]);

    /// <summary>Version three adds an optional influence radius in world units for direct light and GI probe bounces.</summary>
    public static ComponentSchema PointLightSchemaV3 { get; } = new(PointLightId, 3,
        [.. PointLightSchemaV2.Properties.Values, new("influenceRadius", PropertyValueKind.Number, PropertyValue.From(0d))],
        requiredTypes: [BuiltInComponents.TransformId]);

    /// <summary>Registers lighting components on a scene registry builder with Transform support.</summary>
    public static ComponentRegistryBuilder Register(ComponentRegistryBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Register<PointLight>(PointLightSchema, ReadPointLight, validate: context => { ReadPointLight(context); });
        builder.Register<PointLight>(PointLightSchemaV2, ReadPointLight, validate: context => { ReadPointLight(context); });
        builder.Register<PointLight>(PointLightSchemaV3, ReadPointLight, validate: context => { ReadPointLight(context); });
        return builder;
    }

    private static PointLight ReadPointLight(ComponentValidationContext context)
    {
        var influenceRadius = context.Schema.Version >= 3 ? context.GetSingle("influenceRadius", 0) : 0;
        if (context.Schema.Version >= 3 && influenceRadius == 0 && context.GetNumber("influenceRadius") > 0)
            throw new ArgumentOutOfRangeException(nameof(PointLight.InfluenceRadius), "Influence radius is too small to represent.");
        var light = new PointLight(
            new(context.GetSingle("colorR", 0, 1), context.GetSingle("colorG", 0, 1), context.GetSingle("colorB", 0, 1)),
            context.GetSingle("intensity", 0, PointLight.MaximumIntensity), context.GetBoolean("enabled"))
        {
            ShadowRadius = context.Schema.Version >= 2 ? context.GetSingle("shadowRadius", 0, PointLight.MaximumShadowRadius) : 0,
            InfluenceRadius = influenceRadius
        };
        light.Validate();
        return light;
    }

    private static ComponentPropertySchema Number(string name) => new(name, PropertyValueKind.Number, PropertyValue.From(1d));
}
