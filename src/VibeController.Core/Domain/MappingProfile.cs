using System.Collections.Immutable;

namespace VibeController.Core.Domain;

public sealed record MappingProfile(ImmutableDictionary<ControllerControl, MappedAction> Mappings)
{
    public bool TryGetAction(ControllerControl control, out MappedAction action) =>
        Mappings.TryGetValue(control, out action!);

    public MappingProfile WithMapping(ControllerControl control, MappedAction action) =>
        this with { Mappings = Mappings.SetItem(control, action) };

    public MappingProfile WithMappings(IEnumerable<KeyValuePair<ControllerControl, MappedAction>> mappings) =>
        this with { Mappings = Mappings.SetItems(mappings) };
}
