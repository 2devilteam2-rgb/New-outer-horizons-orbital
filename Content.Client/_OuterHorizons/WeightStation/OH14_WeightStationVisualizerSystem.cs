using System.Numerics;
using Content.Shared._OuterHorizons.WeightStation;
using Content.Shared.Buckle.Components;
using Robust.Client.Animations;
using Robust.Client.GameObjects;
using Robust.Shared.Map;

namespace Content.Client._OuterHorizons.WeightStation;

/// <summary>
/// Draws the slotted barbell on the furniture, or as an overlay while someone is pressing it.
/// </summary>
public sealed partial class OH14_WeightStationVisualizerSystem : VisualizerSystem<OH14_WeightStationComponent>
{
    [Dependency] private AnimationPlayerSystem _animation = default!;

    private const string OverlayLayer = "barbell-overlay";
    private const string LiftAnimation = "oh14-weight-station-lift";

    private readonly Dictionary<EntityUid, EntityUid> _overlays = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<OH14_WeightStationComponent, EntityTerminatingEvent>(OnTerminating);
    }

    private void OnTerminating(Entity<OH14_WeightStationComponent> ent, ref EntityTerminatingEvent args)
    {
        if (_overlays.Remove(ent.Owner, out var overlay))
            QueueDel(overlay);
    }

    protected override void OnAppearanceChange(
        EntityUid uid,
        OH14_WeightStationComponent component,
        ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null)
            return;

        if (!args.TryGetData<bool>(OH14_WeightStationVisuals.BarAttached, out var barAttached))
            barAttached = false;

        if (!args.TryGetData<bool>(OH14_WeightStationVisuals.Lifting, out var lifting))
            lifting = component.Lifting;

        var occupied = TryComp<StrapComponent>(uid, out var strap) && strap.BuckledEntities.Count > 0;
        var overlay = EnsureOverlay(uid, component);

        if (SpriteSystem.LayerMapTryGet((uid, args.Sprite), component.SlotId, out var furnitureLayer, false))
        {
            var showOnFurniture = barAttached && !occupied;
            SpriteSystem.LayerSetVisible((uid, args.Sprite), furnitureLayer, showOnFurniture);
            if (showOnFurniture)
            {
                SpriteSystem.LayerSetData((uid, args.Sprite), furnitureLayer, new PrototypeLayerData
                {
                    RsiPath = component.OverlayRsi.ToString(),
                    State = component.RestState,
                    Visible = true,
                });
            }
        }

        if (!TryComp<SpriteComponent>(overlay, out var overlaySprite))
            return;

        if (!SpriteSystem.LayerMapTryGet((overlay, overlaySprite), OverlayLayer, out var overlayLayer, false))
        {
            SpriteSystem.LayerMapSet((overlay, overlaySprite), OverlayLayer, 0);
            overlayLayer = 0;
        }

        _animation.Stop(overlay, LiftAnimation);

        var showOverlay = barAttached && occupied;
        SpriteSystem.LayerSetVisible((overlay, overlaySprite), overlayLayer, showOverlay);
        SpriteSystem.LayerSetAutoAnimated((overlay, overlaySprite), overlayLayer, false);

        if (!showOverlay)
            return;

        SpriteSystem.LayerSetData((overlay, overlaySprite), overlayLayer, new PrototypeLayerData
        {
            RsiPath = component.OverlayRsi.ToString(),
            State = component.RestState,
            Visible = true,
        });

        if (!lifting)
            return;

        var animation = new Animation
        {
            Length = TimeSpan.FromSeconds(Math.Max(0.1f, component.LiftDuration)),
            AnimationTracks =
            {
                new AnimationTrackSpriteFlick
                {
                    LayerKey = OverlayLayer,
                    KeyFrames =
                    {
                        new AnimationTrackSpriteFlick.KeyFrame(component.LiftState, 0f),
                    },
                },
            },
        };

        _animation.Play(overlay, animation, LiftAnimation);
    }

    private EntityUid EnsureOverlay(EntityUid station, OH14_WeightStationComponent component)
    {
        if (_overlays.TryGetValue(station, out var existing) && !TerminatingOrDeleted(existing))
            return existing;

        var overlay = SpawnAttachedTo(component.OverlayPrototype, new EntityCoordinates(station, Vector2.Zero));
        _overlays[station] = overlay;
        return overlay;
    }
}
