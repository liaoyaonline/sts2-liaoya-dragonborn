import json, pathlib, re

# 兼容两种目录布局：项目根目录（scripts/build_treasure.py）与桌面沙箱（scripts/build_treasure.py）。
def find_inputs():
    if pathlib.Path('scratch-data/monsters.json').exists():
        return (pathlib.Path('scratch-data/monsters.json'),
                pathlib.Path('scratch-data/eng/monsters.json'),
                pathlib.Path('scratch'),
                pathlib.Path('DragonbornMod'),
                pathlib.Path('scripts'))
    return (pathlib.Path('input/monsters_zh.json'),
            pathlib.Path('input/monsters_en.json'),
            pathlib.Path('input/creature_visuals'),
            pathlib.Path('out'),
            pathlib.Path('out'))

zh_path, en_path, visuals_root, mod_root, scripts_root = find_inputs()
zh = json.load(open(zh_path, encoding='utf-8'))
en = json.load(open(en_path, encoding='utf-8'))
entries = sorted(k[:-5] for k in zh if k.endswith('.name'))

THEMES = [
    'FANG','CORRODE','SWARM','PLUNDER','RITE','CARAPACE','WINGS','SHADE',
    'DETONATE','CRYSTAL','THORNS','REGALIA','SIEGE','VITAL','HOURGLASS','HEX'
]

SUFFIX_ZH = {
    'FANG':'尖牙','CORRODE':'腐蚀','SWARM':'群袭','PLUNDER':'战利品','RITE':'秘仪',
    'CARAPACE':'甲壳','WINGS':'羽翼','SHADE':'幽影','DETONATE':'爆裂','CRYSTAL':'晶能',
    'THORNS':'棘刺','REGALIA':'王藏','SIEGE':'机核','VITAL':'生机','HOURGLASS':'时砂','HEX':'咒影',
}
SUFFIX_EN = {
    'FANG':'Fang','CORRODE':'Corrosion','SWARM':'Swarm','PLUNDER':'Plunder','RITE':'Rite',
    'CARAPACE':'Carapace','WINGS':'Wings','SHADE':'Shade','DETONATE':'Detonation','CRYSTAL':'Crystal',
    'THORNS':'Thorns','REGALIA':'Regalia','SIEGE':'Core','VITAL':'Vitality','HOURGLASS':'Hourglass','HEX':'Hex',
}
DESC_ZH = {
    'FANG':'造成{Damage:diff()}点伤害。\n施加{DragonBurnPower:diff()}层[gold]灼烧[/gold]。',
    'CORRODE':'施加{DragonBurnPower:diff()}层[gold]灼烧[/gold]和{WeakPower:diff()}层[gold]虚弱[/gold]。',
    'SWARM':'对所有敌人造成{Damage:diff()}点伤害。\n对所有敌人施加{DragonBurnPower:diff()}层[gold]灼烧[/gold]。',
    'PLUNDER':'造成{Damage:diff()}点伤害。\n获得{DragonEnergyPower:diff()}点[gold]龙裔能量[/gold]。',
    'RITE':'获得{DragonEnergyPower:diff()}点[gold]龙裔能量[/gold]。\n对所有敌人施加{DragonBurnPower:diff()}层[gold]灼烧[/gold]。',
    'CARAPACE':'获得{Block:diff()}点[gold]格挡[/gold]。\n抽{Cards:diff()}张牌。',
    'WINGS':'获得{Block:diff()}点[gold]格挡[/gold]。\n对所有敌人施加{WeakPower:diff()}层[gold]虚弱[/gold]。\n抽{Cards:diff()}张牌。',
    'SHADE':'对所有敌人施加{VulnerablePower:diff()}层[gold]易伤[/gold]和{DragonBurnPower:diff()}层[gold]灼烧[/gold]。',
    'DETONATE':'对所有敌人造成{Damage:diff()}点伤害。\n对所有敌人施加{DragonBurnPower:diff()}层[gold]灼烧[/gold]。',
    'CRYSTAL':'获得{DragonEnergyPower:diff()}点[gold]龙裔能量[/gold]。\n抽{Cards:diff()}张牌。',
    'THORNS':'获得{Block:diff()}点[gold]格挡[/gold]。\n对所有敌人施加{DragonBurnPower:diff()}层[gold]灼烧[/gold]。',
    'REGALIA':'获得{Block:diff()}点[gold]格挡[/gold]。\n对所有敌人施加{DragonBurnPower:diff()}层[gold]灼烧[/gold]和{WeakPower:diff()}层[gold]虚弱[/gold]。\n获得{DragonEnergyPower:diff()}点[gold]龙裔能量[/gold]。',
    'SIEGE':'对所有敌人造成{Damage:diff()}点伤害。\n获得{Block:diff()}点[gold]格挡[/gold]。',
    'VITAL':'获得{Block:diff()}点[gold]格挡[/gold]。\n抽{Cards:diff()}张牌。',
    'HOURGLASS':'获得{DragonEnergyPower:diff()}点[gold]龙裔能量[/gold]。\n抽{Cards:diff()}张牌。',
    'HEX':'施加{DragonBurnPower:diff()}层[gold]灼烧[/gold]、{WeakPower:diff()}层[gold]虚弱[/gold]和{VulnerablePower:diff()}层[gold]易伤[/gold]。',
}
DESC_EN = {
    'FANG':'Deal {Damage:diff()} damage.\nApply {DragonBurnPower:diff()} [gold]Burn[/gold].',
    'CORRODE':'Apply {DragonBurnPower:diff()} [gold]Burn[/gold] and {WeakPower:diff()} [gold]Weak[/gold].',
    'SWARM':'Deal {Damage:diff()} damage to ALL enemies.\nApply {DragonBurnPower:diff()} [gold]Burn[/gold] to ALL enemies.',
    'PLUNDER':'Deal {Damage:diff()} damage.\nGain {DragonEnergyPower:diff()} [gold]Dragon Energy[/gold].',
    'RITE':'Gain {DragonEnergyPower:diff()} [gold]Dragon Energy[/gold].\nApply {DragonBurnPower:diff()} [gold]Burn[/gold] to ALL enemies.',
    'CARAPACE':'Gain {Block:diff()} [gold]Block[/gold].\nDraw {Cards:diff()} card(s).',
    'WINGS':'Gain {Block:diff()} [gold]Block[/gold].\nApply {WeakPower:diff()} [gold]Weak[/gold] to ALL enemies.\nDraw {Cards:diff()} card(s).',
    'SHADE':'Apply {VulnerablePower:diff()} [gold]Vulnerable[/gold] and {DragonBurnPower:diff()} [gold]Burn[/gold] to ALL enemies.',
    'DETONATE':'Deal {Damage:diff()} damage to ALL enemies.\nApply {DragonBurnPower:diff()} [gold]Burn[/gold] to ALL enemies.',
    'CRYSTAL':'Gain {DragonEnergyPower:diff()} [gold]Dragon Energy[/gold].\nDraw {Cards:diff()} card(s).',
    'THORNS':'Gain {Block:diff()} [gold]Block[/gold].\nApply {DragonBurnPower:diff()} [gold]Burn[/gold] to ALL enemies.',
    'REGALIA':'Gain {Block:diff()} [gold]Block[/gold].\nApply {DragonBurnPower:diff()} [gold]Burn[/gold] and {WeakPower:diff()} [gold]Weak[/gold] to ALL enemies.\nGain {DragonEnergyPower:diff()} [gold]Dragon Energy[/gold].',
    'SIEGE':'Deal {Damage:diff()} damage to ALL enemies.\nGain {Block:diff()} [gold]Block[/gold].',
    'VITAL':'Gain {Block:diff()} [gold]Block[/gold].\nDraw {Cards:diff()} card(s).',
    'HOURGLASS':'Gain {DragonEnergyPower:diff()} [gold]Dragon Energy[/gold].\nDraw {Cards:diff()} card(s).',
    'HEX':'Apply {DragonBurnPower:diff()} [gold]Burn[/gold], {WeakPower:diff()} [gold]Weak[/gold] and {VulnerablePower:diff()} [gold]Vulnerable[/gold].',
}

# 逐怪主题映射：效果与怪物本身的动作/主题相关。
M = {
'AEONGLASS':'HOURGLASS','ARCHITECT':'REGALIA','ASSASSIN_RUBY_RAIDER':'PLUNDER','ATTACK_MOVE_MONSTER':'FANG',
'AXEBOT':'SIEGE','AXE_RUBY_RAIDER':'PLUNDER','BATTLE_FRIEND_V1':'SIEGE','BATTLE_FRIEND_V2':'SIEGE','BATTLE_FRIEND_V3':'SIEGE',
'BIG_DUMMY':'CARAPACE','BOWLBUG_EGG':'VITAL','BOWLBUG_NECTAR':'VITAL','BOWLBUG_ROCK':'CARAPACE','BOWLBUG_SILK':'CORRODE',
'BRUTE_RUBY_RAIDER':'PLUNDER','BYGONE_EFFIGY':'SHADE','BYRDINE_MONSTER':'WINGS','BYRDONIS':'WINGS','BYRDONIS_NEST':'VITAL',
'BYRDPIP':'WINGS','CALCIFIED_CULTIST':'RITE','CEREMONIAL_BEAST':'DETONATE','CHOMPER':'FANG','COCOON':'VITAL',
'CORPSE_SLUG':'CORRODE','CROSSBOW_RUBY_RAIDER':'PLUNDER','CRUSHER':'FANG','CUBEX_CONSTRUCT':'SIEGE','DAMP_CULTIST':'RITE',
'DECIMILLIPEDE_SEGMENT':'SWARM','DEPRECATED_MONSTER':'SHADE','DEVOTED_SCULPTOR':'RITE','ENTOMANCER':'SWARM',
'EXOSKELETON':'CARAPACE','EYE_WITH_TEETH':'FANG','FABRICATOR':'SIEGE','FAKE_MERCHANT_MONSTER':'PLUNDER','FAT_GREMLIN':'PLUNDER',
'FLAIL_KNIGHT':'DETONATE','FLYCONID':'CORRODE','FOGMOG':'SHADE','FOSSIL_STALKER':'FANG','FROG_KNIGHT':'CARAPACE',
'FUZZY_WURM_CRAWLER':'CORRODE','GAS_BOMB':'DETONATE','GAZING_MOTH':'WINGS','GEM_EATER':'CRYSTAL','GLOBE_HEAD':'DETONATE',
'GREMLIN_MERC':'PLUNDER','GUARDBOT':'CARAPACE','HATCHLING':'VITAL','HAUNTED_SHIP':'SHADE','HUNTER_KILLER':'FANG',
'INFESTED_PRISM':'CRYSTAL','INKLET':'SHADE','KIN_FOLLOWER':'RITE','KIN_PRIEST':'RITE','KNOWLEDGE_DEMON':'HEX',
'LAGAVULIN_MATRIARCH':'REGALIA','LEAF_SLIME_M':'CORRODE','LEAF_SLIME_S':'CORRODE','LIVING_FOG':'SHADE','LIVING_SHIELD':'CARAPACE',
'LOUSE_PROGENITOR':'SWARM','MAGI_KNIGHT':'CRYSTAL','MAWLER':'FANG','MECHA_KNIGHT':'SIEGE',
'MOCK_ATTACK_AND_SUMMON_MINION_MONSTER':'SWARM','MOCK_ATTACK_MONSTER':'FANG','MYSTERIOUS_KNIGHT':'REGALIA','MYTE':'CORRODE',
'NIBBIT':'FANG','NOISEBOT':'DETONATE','OSTY':'CARAPACE','OVICOPTER':'WINGS','OWL_MAGISTRATE':'REGALIA','PAELS_LEGION':'REGALIA',
'PARAFRIGHT':'HEX','PHANTASMAL_GARDENER':'THORNS','PHROG_PARASITE':'CORRODE','PUNCH_CONSTRUCT':'SIEGE','QUEEN':'REGALIA',
'ROCKET':'DETONATE','SCROLL_OF_BITING':'FANG','SEAPUNK':'PLUNDER','SEWER_CLAM':'CARAPACE','SHRINKER_BEETLE':'CARAPACE',
'SKULKING_COLONY':'SWARM','SLIMED_BERSERKER':'CORRODE','SLITHERING_STRANGLER':'FANG','SLUDGE_SPINNER':'CORRODE',
'SLUMBERING_BEETLE':'CARAPACE','SNAPPING_JAXFRUIT':'CRYSTAL','SNEAKY_GREMLIN':'PLUNDER','SOUL_FYSH':'SHADE','SOUL_NEXUS':'HEX',
'SPECTRAL_KNIGHT':'SHADE','SPINY_TOAD':'THORNS','STABBOT':'SIEGE','TERROR_EEL':'FANG','TEST_SUBJECT':'REGALIA',
'THE_ADVERSARY_MK_ONE':'REGALIA','THE_ADVERSARY_MK_THREE':'DETONATE','THE_ADVERSARY_MK_TWO':'REGALIA',
'THE_ARM':'FANG','THE_BELL':'DETONATE','THE_DREAMER':'HEX','THE_FORGOTTEN':'HEX','THE_INSATIABLE':'FANG',
'THE_LOST':'SHADE','THE_OBSCURA':'SHADE','THIEVING_HOPPER':'PLUNDER','TOADPOLE':'THORNS','TORCH_HEAD_AMALGAM':'DETONATE',
'TOUGH_EGG':'VITAL','TRACKER_RUBY_RAIDER':'PLUNDER','TUNNELER':'FANG','TURRET_OPERATOR':'SIEGE','TWIG_SLIME_M':'THORNS',
'TWIG_SLIME_S':'THORNS','TWO_TAILED_RAT':'CORRODE','VANTOM':'SHADE','VINE_SHAMBLER':'THORNS','WATERFALL_GIANT':'REGALIA',
'WRIGGLER':'SWARM','WUPPY':'FANG','ZAPBOT':'DETONATE',
}
missing = [e for e in entries if e not in M]
if missing:
    raise SystemExit('missing theme mapping: ' + ', '.join(missing))
extra = [e for e in M if e not in entries]
if extra:
    raise SystemExit('extra theme mapping: ' + ', '.join(extra))

BOSSES = {
 'ARCHITECT','QUEEN','AEONGLASS','TEST_SUBJECT','THE_INSATIABLE','THE_LOST','THE_FORGOTTEN','THE_OBSCURA',
 'THE_DREAMER','THE_ADVERSARY_MK_ONE','THE_ADVERSARY_MK_TWO','THE_ADVERSARY_MK_THREE','WATERFALL_GIANT',
 'THE_BELL','THE_ARM','SOUL_NEXUS','KNOWLEDGE_DEMON','PAELS_LEGION','CEREMONIAL_BEAST'
}
ELITES = {
 'LAGAVULIN_MATRIARCH','OWL_MAGISTRATE','FLAIL_KNIGHT','MAGI_KNIGHT','MECHA_KNIGHT','FROG_KNIGHT',
 'SPECTRAL_KNIGHT','MYSTERIOUS_KNIGHT','BYRDONIS','GAS_BOMB','BYGONE_EFFIGY','SHRINKER_BEETLE','LOUSE_PROGENITOR',
 'TORCH_HEAD_AMALGAM','GEM_EATER','SOUL_FYSH','TURRET_OPERATOR','HAUNTED_SHIP'
}

def pascal(entry):
    return ''.join(p.capitalize() for p in entry.lower().split('_') if p)

def class_slug(name):
    s = re.sub(r'(?<=[A-Za-z0-9])([A-Z])', r'_\1', name)
    s = re.sub(r'\s+', '_', s.upper())
    return re.sub(r'[^A-Z0-9_]', '', s)

(mod_root / 'Cards').mkdir(parents=True, exist_ok=True)
(mod_root / 'Core').mkdir(parents=True, exist_ok=True)
lines = ['using System.Collections.Generic;', '', 'namespace DragonbornMod.Cards;', '',
         '// 由 scripts/build_treasure.py 自动生成：每个怪物一张专属财宝卡（共 %d 张）。' % len(entries)]
monster_to_card = {}
for entry in entries:
    cls = 'Treasure' + pascal(entry)
    expect = 'TREASURE_' + entry
    assert class_slug(cls) == expect, (cls, class_slug(cls), expect)
    theme = M[entry]
    tier = 2 if entry in BOSSES else (1 if entry in ELITES else 0)
    monster_to_card[entry] = expect
    lines.append('')
    lines.append('[BaseLib.Utils.Attributes.CustomID("%s")]' % expect)
    lines.append('public sealed class %s : MonsterTreasureCard' % cls)
    lines.append('{')
    lines.append('    public override string MonsterEntry => "%s";' % entry)
    lines.append('    public override TreasureTheme Theme => TreasureTheme.%s;' % theme)
    lines.append('    protected override int Tier => %d;' % tier)
    lines.append('}')
(mod_root / 'Cards' / 'MonsterTreasureCards.cs').write_text('\n'.join(lines) + '\n', encoding='utf-8')

reg = ['using System.Collections.Generic;', '', 'namespace DragonbornMod.Core;', '',
       '/// <summary>怪物条目（大写）→ 财宝卡条目（大写）的映射，自动生成。</summary>',
       'public static class TreasureRegistry', '{',
       '    public static readonly Dictionary<string, string> MonsterToCard = new Dictionary<string, string>()', '    {']
for entry in entries:
    reg.append('        ["%s"] = "%s",' % (entry, monster_to_card[entry]))
# 多段式怪物（如残杀千足虫前/中/后段）共用同一张财宝卡
for alias, target in [('DECIMILLIPEDE_SEGMENT_FRONT', 'DECIMILLIPEDE_SEGMENT'),
                      ('DECIMILLIPEDE_SEGMENT_MIDDLE', 'DECIMILLIPEDE_SEGMENT'),
                      ('DECIMILLIPEDE_SEGMENT_BACK', 'DECIMILLIPEDE_SEGMENT')]:
    reg.append('        ["%s"] = "%s",' % (alias, monster_to_card[target]))
reg.append('    };')
reg.append('}')
(mod_root / 'Core' / 'TreasureRegistry.cs').write_text('\n'.join(reg) + '\n', encoding='utf-8')

# 怪物视觉资源 → Spine 图集 PNG 的路径映射（运行时从图集裁出怪物主体作为财宝卡卡面）
art = {}
for tscn in sorted(visuals_root.rglob('*.tscn')):
    entry = tscn.stem.upper()
    if entry not in M:
        continue
    txt = tscn.read_text(encoding='utf-8', errors='ignore')
    m = re.search(r'type="SpineSkeletonDataResource"[^\n]*?path="res://(animations/monsters/[^"]+)"', txt)
    if not m:
        continue
    res = m.group(1)
    if res.endswith('_skel_data.tres'):
        png = res[:-len('_skel_data.tres')] + '.png'
    elif res.endswith('.tres'):
        png = res[:-5] + '.png'
    else:
        continue
    art[entry] = png
art_lines = ['using System.Collections.Generic;', '', 'namespace DragonbornMod.Core;', '',
             '/// <summary>怪物条目 → 游戏内怪物 Spine 图集纹理路径（用于生成专属财宝卡卡面），自动生成。</summary>',
             'public static class TreasureArtRegistry', '{',
             '    public static readonly Dictionary<string, string> MonsterTexture = new Dictionary<string, string>()', '    {']
for entry in sorted(art):
    art_lines.append('        ["%s"] = "%s",' % (entry, art[entry]))
art_lines.append('    };')
art_lines.append('}')
(mod_root / 'Core' / 'TreasureArtRegistry.cs').write_text('\n'.join(art_lines) + '\n', encoding='utf-8')

loc = {'zh': {}, 'en': {}}
for entry in entries:
    key = 'TREASURE_' + entry
    theme = M[entry]
    zname = zh.get(entry + '.name', entry)
    ename = en.get(entry + '.name', entry.title())
    loc['zh'][key + '.title'] = '「%s」·%s' % (zname, SUFFIX_ZH[theme])
    loc['zh'][key + '.description'] = DESC_ZH[theme]
    loc['en'][key + '.title'] = "%s's %s" % (ename, SUFFIX_EN[theme])
    loc['en'][key + '.description'] = DESC_EN[theme]

# 更新完整 cards.json（保留原有非财宝卡条目，覆盖全部财宝卡条目）
def merge_cards(old_path, lang, out_path):
    data = json.loads(pathlib.Path(old_path).read_text(encoding='utf-8'))
    for k in list(data):
        if k.startswith('TREASURE_'):
            del data[k]
    data.update(loc[lang])
    pathlib.Path(out_path).write_text(json.dumps(data, ensure_ascii=False, indent=2, sort_keys=True), encoding='utf-8')

if pathlib.Path('input/zhs_cards.json').exists():
    scripts_root.mkdir(parents=True, exist_ok=True)
    (scripts_root / 'treasure_cards_loc.json').write_text(json.dumps(loc, ensure_ascii=False, indent=1), encoding='utf-8')
    merge_cards('input/zhs_cards.json', 'zh', mod_root / 'zhs_cards.json')
    merge_cards('input/eng_cards.json', 'en', mod_root / 'eng_cards.json')
else:
    pathlib.Path('scripts/treasure_cards_loc.json').write_text(json.dumps(loc, ensure_ascii=False, indent=1), encoding='utf-8')

print('generated', len(entries), 'treasure cards; art mapped:', len(art))
