using System.Collections.Generic;
using BaseLib.Abstracts;
using BaseLib.Utils.Attributes;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using DragonbornMod.Cards;
using DragonbornMod.Core;
using DragonbornMod.Pools;
using DragonbornMod.Relics;

namespace DragonbornMod.Characters;

/// <summary>龙裔：半龙人 → 半人半龙 → 红龙。继承 BaseLib 的 CustomCharacterModel，注册与资源映射走 BaseLib。</summary>
[CustomID("DRAGONBORN")]
public sealed class Dragonborn : CustomCharacterModel
{
    public override CharacterGender Gender => CharacterGender.Masculine;
    public override Color NameColor => new Color("E0483C");
    public override int StartingHp => 75;
    public override float DeathAnimTime => 1.15f;

    public override CardPoolModel CardPool => ModelDb.CardPool<DragonbornCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<DragonbornRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<DragonbornPotionPool>();

    public override IEnumerable<CardModel> StartingDeck => new CardModel[]
    {
        ModelDb.Card<DragonbornClawStrike>(),
        ModelDb.Card<DragonbornClawStrike>(),
        ModelDb.Card<DragonbornClawStrike>(),
        ModelDb.Card<DragonbornClawStrike>(),
        ModelDb.Card<DragonbornScaleDefend>(),
        ModelDb.Card<DragonbornScaleDefend>(),
        ModelDb.Card<DragonbornScaleDefend>(),
        ModelDb.Card<DragonbornScaleDefend>(),
        ModelDb.Card<DragonbornBreath>(),
        ModelDb.Card<DragonbornGatherEnergy>()
    };

    public override IReadOnlyList<RelicModel> StartingRelics => new RelicModel[] { ModelDb.Relic<DragonbornBloodAmulet>() };

    public override Color EnergyLabelOutlineColor => new Color("801212FF");
    public override Color DialogueColor => new Color("590700");
    public override VfxColor SpeechBubbleColor => VfxColor.Red;
    public override Color MapDrawingColor => new Color("CB282B");
    public override Color RemoteTargetingLineColor => new Color("E15847FF");
    public override Color RemoteTargetingLineOutline => new Color("801212FF");

    public override List<string> GetArchitectAttackVfx() => new List<string>
    {
        "vfx/vfx_attack_blunt",
        "vfx/vfx_attack_slash"
    };

    // ---- BaseLib 字符资源映射：未自绘的部分沿用铁甲战士占位 ----
    public override string? CustomVisualPath => SceneHelper.GetScenePath("creature_visuals/ironclad");
    public override string? CustomIconTexturePath => ImageHelper.GetImagePath("ui/top_panel/character_icon_ironclad.png");
    public override string? CustomIconOutlineTexturePath => ImageHelper.GetImagePath("ui/top_panel/character_icon_ironclad_outline.png");
    public override string? CustomIconPath => SceneHelper.GetScenePath("ui/character_icons/ironclad_icon");
    public override string? CustomEnergyCounterPath => SceneHelper.GetScenePath("combat/energy_counters/ironclad_energy_counter");
    public override string? CustomMerchantAnimPath => SceneHelper.GetScenePath("merchant/characters/ironclad_merchant");
    public override string? CustomRestSiteAnimPath => SceneHelper.GetScenePath("rest_site/characters/ironclad_rest_site");
    public override string? CustomCharacterSelectBg => SceneHelper.GetScenePath("screens/char_select/char_select_bg_ironclad");
    public override string? CustomCharacterSelectTransitionPath => "res://materials/transitions/ironclad_transition_mat.tres";
    public override string? CustomTrailPath => SceneHelper.GetScenePath("vfx/card_trail_ironclad");
    public override string? CustomArmPointingTexturePath => ImageHelper.GetImagePath("ui/hands/multiplayer_hand_ironclad_point.png");
    public override string? CustomArmRockTexturePath => ImageHelper.GetImagePath("ui/hands/multiplayer_hand_ironclad_rock.png");
    public override string? CustomArmPaperTexturePath => ImageHelper.GetImagePath("ui/hands/multiplayer_hand_ironclad_paper.png");
    public override string? CustomArmScissorsTexturePath => ImageHelper.GetImagePath("ui/hands/multiplayer_hand_ironclad_scissors.png");
    public override string? CustomCharacterSelectIconPath => ImageHelper.GetImagePath("packed/character_select/char_select_ironclad.png");
    public override string? CustomCharacterSelectLockedIconPath => ImageHelper.GetImagePath("packed/character_select/char_select_ironclad_locked.png");
    public override string? CustomMapMarkerPath => ImageHelper.GetImagePath("packed/map/icons/map_marker_ironclad.png");
    public override string? CustomAttackSfx => "event:/sfx/characters/ironclad/ironclad_attack";
    public override string? CustomCastSfx => "event:/sfx/characters/ironclad/ironclad_cast";
    public override string? CustomDeathSfx => "event:/sfx/characters/ironclad/ironclad_die";

    public override string CharacterSelectSfx => "event:/sfx/characters/ironclad/ironclad_select";
    public override string CharacterTransitionSfx => "event:/sfx/ui/wipe_ironclad";

    public override NCreatureVisuals? CreateCustomVisuals() => new DragonbornVisuals();

    public override Control? CustomIcon
    {
        get
        {
            var tex = DragonArt.Load("characters/icon_select") ?? DragonArt.Load("characters/select_full");
            var root = new Control { Name = "DragonbornIcon", MouseFilter = Control.MouseFilterEnum.Ignore };
            root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            if (tex != null)
            {
                var rect = new TextureRect
                {
                    Name = "DragonbornPortrait",
                    Texture = tex,
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
                root.AddChild(rect);
                rect.Owner = root;
            }
            return root;
        }
    }
}
