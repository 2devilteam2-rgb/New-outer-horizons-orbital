using Robust.Shared.GameStates;
using Robust.Shared.Utility;

namespace Content.Shared._OuterHorizons.BarbellBench;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class BarbellLiftComponent : Component
{
    [DataField, AutoNetworkedField]
    public float StaminaCost = 15f;

    [DataField, AutoNetworkedField]
    public string EmoteLoc = "oh14-barbell-lift-emote";

    [DataField, AutoNetworkedField]
    public string EmoteLocSelf = "oh14-barbell-lift-emote-self";

    [DataField, AutoNetworkedField]
    public ResPath OverlayRsi = new("/Textures/_OuterHorizons/Objects/Fun/barbell.rsi");
}
