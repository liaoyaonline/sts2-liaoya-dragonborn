# 龙裔 Mod 测试指令手册（杀戮尖塔 2 控制台）

> 指令来自游戏 `Core/DevConsole/ConsoleCommands`。控制台里按 **Tab** 可补全 ID；参数 `<目标序号>` 中 **0 = 玩家本人，敌人从 1 开始**（单人模式）。

## 1. 变身 / 形态（测龙裔卡牌必用）

| 目的 | 指令 |
|---|---|
| 加龙裔能量（8 → 红龙魔，20 → 红龙；会自动走完整体变身流程） | `power dragon_energy_power 8 0` 然后再打一张给能量的牌（如 `play DRAGONBORN_GATHER_ENERGY`）触发变身 |
| 直接切到红龙魔（阶段 1，绕过变身流程） | `power dragon_form_power 1 0` |
| 直接切到红龙（阶段 2，绕过变身流程） | `power dragon_form_power 2 0` |
| 直接给飞行层数 | `power dragon_flight_power 2 0`（红龙魔基础 2 层，红龙基础 3 层） |
| 回到龙裔阶段（清除形态） | 控制台没有移除能力的指令；形态是战斗内状态，用 `fight <遭遇ID>` 重开一场战斗即可 |

注意：`power dragon_form_power` 只加形态能力，**不会**补飞行层数，也**不会**触发「成神仪式印记」的阶段解锁与遗物变身效果；要测这些请用「加龙裔能量 + 打能量牌」的方式。

## 2. 刷牌 / 手牌 / 牌堆

| 目的 | 指令 |
|---|---|
| 把一张龙裔卡加到手牌 | `card DRAGONBORN_FIRE_SNAKE`（默认 hand；手牌上限 10 张） |
| 加到抽牌堆 / 弃牌堆 / 消耗堆 | `card DRAGONBORN_FIRE_SNAKE draw` ／ `discard` ／ `exhaust`（牌堆名：`draw` `hand` `discard` `exhaust` `deck`） |
| 从手牌或牌堆移除 | `remove_card DRAGONBORN_FIRE_SNAKE hand` |
| 升级手牌第 N 张（0 起） | `upgrade 0` |
| 抽牌 | `draw 3` |
| 直接打出某张手牌（可带目标序号） | `play DRAGONBORN_FIRE_SNAKE 1`（1 = 第 1 个敌人） |
| 查找可用 ID | 控制台 `dump`（把全部模型 ID 打到控制台与日志）；或在 `card ` 后按 Tab |

## 3. 关卡 / 敌人 / 战斗流程

| 目的 | 指令 |
|---|---|
| 跳到指定遭遇（换对面怪物用这个） | `fight AXEBOTS_NORMAL`（`fight ` 后按 Tab 有全部遭遇 ID；可加随机种子 `fight AXEBOTS_NORMAL 123`） |
| 随机进某类房间 | `room monster` / `room elite` / `room boss` / `room event`（房间类型 Tab 可补全） |
| 跳到指定事件 | `event <eventId>` |
| 跳到某幕 | `act 1` / `act 2` / `act 3` |
| 杀敌（0 起，或 all） | `kill 0` / `kill all` |
| 赢下当前战斗 / 通关 | `win` / `win run` |
| 自杀 | `die` |
| 对敌人或自己造成伤害 | `damage 10`（全体敌人）/ `damage 10 0`（0 = 玩家） |
| 给格挡 | `block 20` / `block 20 1` |
| 给任意能力（含敌人身上的灼烧等） | `power <能力ID> <层数> <目标序号>`，如 `power dragon_burn_power 10 1`（1 号敌人 10 层灼烧）、`power dragon_scorch_power 1 1`（给敌人挂「焚烧」增幅） |

### 普通怪物遭遇（60 个怪物 / 42 个普通遭遇）

对应财宝卡 `TREASURE_<怪物条目>`，用 `card TREASURE_XXX` 抽到手里测卡，用 `fight <遭遇>` 换对面怪物 / 对比体型。

普通遭遇能遇到的怪物条目（60 个）：`ASSASSIN_RUBY_RAIDER`、`AXEBOT`、`AXE_RUBY_RAIDER`、`BOWLBUG_EGG`、`BOWLBUG_NECTAR`、`BOWLBUG_ROCK`、`BOWLBUG_SILK`、`BRUTE_RUBY_RAIDER`、`CALCIFIED_CULTIST`、`CHOMPER`、`CORPSE_SLUG`、`CROSSBOW_RUBY_RAIDER`、`CUBEX_CONSTRUCT`、`DAMP_CULTIST`、`EXOSKELETON`、`EYE_WITH_TEETH`、`FABRICATOR`、`FAT_GREMLIN`、`FLYCONID`、`FOGMOG`、`FOSSIL_STALKER`、`FROG_KNIGHT`、`FUZZY_WURM_CRAWLER`、`GAS_BOMB`、`GLOBE_HEAD`、`GREMLIN_MERC`、`HAUNTED_SHIP`、`HUNTER_KILLER`、`INKLET`、`LEAF_SLIME_M`、`LEAF_SLIME_S`、`LIVING_FOG`、`LOUSE_PROGENITOR`、`MAWLER`、`MYTE`、`NIBBIT`、`OVICOPTER`、`OWL_MAGISTRATE`、`PARAFRIGHT`、`PUNCH_CONSTRUCT`、`SCROLL_OF_BITING`、`SEAPUNK`、`SEWER_CLAM`、`SHRINKER_BEETLE`、`SLIMED_BERSERKER`、`SLITHERING_STRANGLER`、`SLUMBERING_BEETLE`、`SNAPPING_JAXFRUIT`、`SNEAKY_GREMLIN`、`SPINY_TOAD`、`THE_FORGOTTEN`、`THE_LOST`、`THE_OBSCURA`、`TOUGH_EGG`、`TRACKER_RUBY_RAIDER`、`TUNNELER`、`TWIG_SLIME_M`、`TWIG_SLIME_S`、`TWO_TAILED_RAT`、`VINE_SHAMBLER`

#### 普通遭遇（42 个，非精英 / 非首领）

| 遭遇 ID | 里面的怪（中文 → 财宝卡 `TREASURE_<条目>`） |
|---|---|
| `fight AXEBOTS_NORMAL` | 巨斧机器人（`TREASURE_AXEBOT`） |
| `fight BOWLBUGS_NORMAL` | 盛碗虫（卵）（`TREASURE_BOWLBUG_EGG`） + 盛碗虫（丝）（`TREASURE_BOWLBUG_SILK`） + 盛碗虫（蜜）（`TREASURE_BOWLBUG_NECTAR`） + 盛碗虫（石）（`TREASURE_BOWLBUG_ROCK`） |
| `fight CHOMPERS_NORMAL` | 啃咬机（`TREASURE_CHOMPER`） |
| `fight CONSTRUCT_MENAGERIE_NORMAL` | 拳击构装体（`TREASURE_PUNCH_CONSTRUCT`） + 方柱构装体（`TREASURE_CUBEX_CONSTRUCT`） |
| `fight CORPSE_SLUGS_NORMAL` | 噬尸蛞蝓（`TREASURE_CORPSE_SLUG`） |
| `fight CUBEX_CONSTRUCT_NORMAL` | 方柱构装体（`TREASURE_CUBEX_CONSTRUCT`） |
| `fight CULTISTS_NORMAL` | 钙化邪教徒（`TREASURE_CALCIFIED_CULTIST`） + 潮湿邪教徒（`TREASURE_DAMP_CULTIST`） |
| `fight EXOSKELETONS_NORMAL` | 外骨骼虫（`TREASURE_EXOSKELETON`） |
| `fight FABRICATOR_NORMAL` | 组装师（`TREASURE_FABRICATOR`） |
| `fight FLYCONID_NORMAL` | 树叶史莱姆（中）（`TREASURE_LEAF_SLIME_M`） + 树枝史莱姆（中）（`TREASURE_TWIG_SLIME_M`） + 飞蝇菌子（`TREASURE_FLYCONID`） |
| `fight FOGMOG_NORMAL` | 雾菇（`TREASURE_FOGMOG`） + 利齿之眼（`TREASURE_EYE_WITH_TEETH`） |
| `fight FOSSIL_STALKER_NORMAL` | 化石追踪者（`TREASURE_FOSSIL_STALKER`） |
| `fight FROG_KNIGHT_NORMAL` | 青蛙骑士（`TREASURE_FROG_KNIGHT`） |
| `fight GLOBE_HEAD_NORMAL` | 电球头（`TREASURE_GLOBE_HEAD`） |
| `fight GREMLIN_MERC_NORMAL` | 地精佣兵（`TREASURE_GREMLIN_MERC`） + 胖地精（`TREASURE_FAT_GREMLIN`） + 卑鄙地精（`TREASURE_SNEAKY_GREMLIN`） |
| `fight HAUNTED_SHIP_NORMAL` | 幽灵船（`TREASURE_HAUNTED_SHIP`） |
| `fight HUNTER_KILLER_NORMAL` | 猎人杀手（`TREASURE_HUNTER_KILLER`） |
| `fight INKLETS_NORMAL` | 墨宝（`TREASURE_INKLET`） |
| `fight LIVING_FOG_NORMAL` | 活雾（`TREASURE_LIVING_FOG`） + 气态炸弹（`TREASURE_GAS_BOMB`） |
| `fight LOUSE_PROGENITOR_NORMAL` | 虱虫之祖（`TREASURE_LOUSE_PROGENITOR`） |
| `fight MAWLER_NORMAL` | 蛮兽（`TREASURE_MAWLER`） |
| `fight MYTES_NORMAL` | 异螨（`TREASURE_MYTE`） |
| `fight NIBBITS_NORMAL` | 小啃兽（`TREASURE_NIBBIT`） |
| `fight OVERGROWTH_CRAWLERS` | 缩小甲虫（`TREASURE_SHRINKER_BEETLE`） + 毛绒伏地虫（`TREASURE_FUZZY_WURM_CRAWLER`） |
| `fight OVICOPTER_NORMAL` | 直飞产卵虫（`TREASURE_OVICOPTER`） + 结实的卵（`TREASURE_TOUGH_EGG`） |
| `fight OWL_MAGISTRATE_NORMAL` | 猫头鹰法官（`TREASURE_OWL_MAGISTRATE`） |
| `fight PUNCH_CONSTRUCT_NORMAL` | 拳击构装体（`TREASURE_PUNCH_CONSTRUCT`） |
| `fight RUBY_RAIDERS_NORMAL` | 劫掠者斧手（`TREASURE_AXE_RUBY_RAIDER`） + 劫掠者刺客（`TREASURE_ASSASSIN_RUBY_RAIDER`） + 劫掠者暴徒（`TREASURE_BRUTE_RUBY_RAIDER`） + 劫掠者弩手（`TREASURE_CROSSBOW_RUBY_RAIDER`） + 劫掠者追踪手（`TREASURE_TRACKER_RUBY_RAIDER`） |
| `fight SCROLLS_OF_BITING_NORMAL` | 咬人卷轴（`TREASURE_SCROLL_OF_BITING`） |
| `fight SEAPUNK_NORMAL` | 海洋混混（`TREASURE_SEAPUNK`） + 钙化邪教徒（`TREASURE_CALCIFIED_CULTIST`） |
| `fight SEWER_CLAM_NORMAL` | 下水道蚌（`TREASURE_SEWER_CLAM`） |
| `fight SLIMED_BERSERKER_NORMAL` | 史莱姆狂战士（`TREASURE_SLIMED_BERSERKER`） |
| `fight SLIMES_NORMAL` | 树叶史莱姆（小）（`TREASURE_LEAF_SLIME_S`） + 树枝史莱姆（小）（`TREASURE_TWIG_SLIME_S`） + 树枝史莱姆（中）（`TREASURE_TWIG_SLIME_M`） + 树叶史莱姆（中）（`TREASURE_LEAF_SLIME_M`） |
| `fight SLITHERING_STRANGLER_NORMAL` | 树叶史莱姆（小）（`TREASURE_LEAF_SLIME_S`） + 树枝史莱姆（小）（`TREASURE_TWIG_SLIME_S`） + 树叶史莱姆（中）（`TREASURE_LEAF_SLIME_M`） + 树枝史莱姆（中）（`TREASURE_TWIG_SLIME_M`） + 闪光贾克斯果（`TREASURE_SNAPPING_JAXFRUIT`） + 蛇行扼杀者（`TREASURE_SLITHERING_STRANGLER`） |
| `fight SLUMBERING_BEETLE_NORMAL` | 盛碗虫（石）（`TREASURE_BOWLBUG_ROCK`） + 熟睡甲虫（`TREASURE_SLUMBERING_BEETLE`） + 盛碗虫（丝）（`TREASURE_BOWLBUG_SILK`） |
| `fight SNAPPING_JAXFRUIT_NORMAL` | 闪光贾克斯果（`TREASURE_SNAPPING_JAXFRUIT`） + 飞蝇菌子（`TREASURE_FLYCONID`） |
| `fight SPINY_TOAD_NORMAL` | 棘刺蟾蜍（`TREASURE_SPINY_TOAD`） |
| `fight THE_LOST_AND_FORGOTTEN_NORMAL` | 失落之物（`TREASURE_THE_LOST`） + 遗忘之物（`TREASURE_THE_FORGOTTEN`） |
| `fight THE_OBSCURA_NORMAL` | 胧光怪（`TREASURE_THE_OBSCURA`） + 寄生惧魔（`TREASURE_PARAFRIGHT`） |
| `fight TUNNELER_NORMAL` | 地道虫（`TREASURE_TUNNELER`） + 啃咬机（`TREASURE_CHOMPER`） |
| `fight TWO_TAILED_RATS_NORMAL` | 双尾鼠（`TREASURE_TWO_TAILED_RAT`） |
| `fight VINE_SHAMBLER_NORMAL` | 藤蔓蹒跚者（`TREASURE_VINE_SHAMBLER`） |

#### 仅弱化版与仅事件遭遇（15 个弱化 + 8 个事件）

| 遭遇 ID | 里面的怪 | 说明 |
|---|---|---|
| `fight BOWLBUGS_WEAK` | 盛碗虫（卵）（`TREASURE_BOWLBUG_EGG`） + 盛碗虫（蜜）（`TREASURE_BOWLBUG_NECTAR`） + 盛碗虫（石）（`TREASURE_BOWLBUG_ROCK`） | 弱化遭遇 |
| `fight CORPSE_SLUGS_WEAK` | 噬尸蛞蝓（`TREASURE_CORPSE_SLUG`） | 弱化遭遇 |
| `fight DEVOTED_SCULPTOR_WEAK` | 虔诚雕刻师（`TREASURE_DEVOTED_SCULPTOR`） | 弱化遭遇 |
| `fight EXOSKELETONS_WEAK` | 外骨骼虫（`TREASURE_EXOSKELETON`） | 弱化遭遇 |
| `fight FUZZY_WURM_CRAWLER_WEAK` | 毛绒伏地虫（`TREASURE_FUZZY_WURM_CRAWLER`） | 弱化遭遇 |
| `fight NIBBITS_WEAK` | 小啃兽（`TREASURE_NIBBIT`） | 弱化遭遇 |
| `fight SCROLLS_OF_BITING_WEAK` | 咬人卷轴（`TREASURE_SCROLL_OF_BITING`） | 弱化遭遇 |
| `fight SEAPUNK_WEAK` | 海洋混混（`TREASURE_SEAPUNK`） | 弱化遭遇 |
| `fight SHRINKER_BEETLE_WEAK` | 缩小甲虫（`TREASURE_SHRINKER_BEETLE`） | 弱化遭遇 |
| `fight SLIMES_WEAK` | 树叶史莱姆（小）（`TREASURE_LEAF_SLIME_S`） + 树枝史莱姆（小）（`TREASURE_TWIG_SLIME_S`） + 树叶史莱姆（中）（`TREASURE_LEAF_SLIME_M`） + 树枝史莱姆（中）（`TREASURE_TWIG_SLIME_M`） | 弱化遭遇 |
| `fight SLUDGE_SPINNER_WEAK` | 淤泥旋螺（`TREASURE_SLUDGE_SPINNER`） | 弱化遭遇 |
| `fight THIEVING_HOPPER_WEAK` | 偷窃草蜢（`TREASURE_THIEVING_HOPPER`） | 弱化遭遇 |
| `fight TOADPOLES_WEAK` | 蟾蜍蝌蚪（`TREASURE_TOADPOLE`） | 弱化遭遇 |
| `fight TUNNELER_WEAK` | 地道虫（`TREASURE_TUNNELER`） | 弱化遭遇 |
| `fight TURRET_OPERATOR_WEAK` | 活体盾（`TREASURE_LIVING_SHIELD`） + 高塔炮手（`TREASURE_TURRET_OPERATOR`） | 弱化遭遇 |
| `fight BATTLEWORN_DUMMY_EVENT_V1_ENCOUNTER` | 战斗好伙伴V1.0（`TREASURE_BATTLE_FRIEND_V1`） | 事件遭遇 |
| `fight BATTLEWORN_DUMMY_EVENT_V2_ENCOUNTER` | 战斗好伙伴V2.0（`TREASURE_BATTLE_FRIEND_V2`） | 事件遭遇 |
| `fight BATTLEWORN_DUMMY_EVENT_V3_ENCOUNTER` | 战斗好伙伴V3.0（`TREASURE_BATTLE_FRIEND_V3`） | 事件遭遇 |
| `fight DENSE_VEGETATION_EVENT_ENCOUNTER` | 扭动虫（`TREASURE_WRIGGLER`） | 事件遭遇 |
| `fight FAKE_MERCHANT_EVENT_ENCOUNTER` | 商人？？？（`TREASURE_FAKE_MERCHANT_MONSTER`） | 事件遭遇 |
| `fight MYSTERIOUS_KNIGHT_EVENT_ENCOUNTER` | 神秘骑士（`TREASURE_MYSTERIOUS_KNIGHT`） | 事件遭遇 |
| `fight PUNCH_OFF_EVENT_ENCOUNTER` | 拳击构装体（`TREASURE_PUNCH_CONSTRUCT`） | 事件遭遇 |
| `fight THE_ARCHITECT_EVENT_ENCOUNTER` | 建筑师（`TREASURE_ARCHITECT`） | 事件遭遇 |

另有无对应遭遇的财宝卡怪物条目 26 个（只能用 `card TREASURE_XXX` 测，无法 `fight` 出来）：`ATTACK_MOVE_MONSTER`（攻击行动怪物）、`BIG_DUMMY`（大型假人）、`BYRDINE_MONSTER`（小异鸟）、`BYRDONIS_NEST`（巢）、`BYRDPIP`（异鸟宝宝）、`COCOON`（茧）、`DECIMILLIPEDE_SEGMENT`（残杀千足虫）、`DEPRECATED_MONSTER`（已弃用怪物）、`GAZING_MOTH`（凝视蛾）、`GEM_EATER`（吞宝石者）、`GUARDBOT`（守护机器人）、`HATCHLING`（幼虫）、`MOCK_ATTACK_AND_SUMMON_MINION_MONSTER`（攻击并召唤爪牙怪物）、`MOCK_ATTACK_MONSTER`（攻击怪物）、`NOISEBOT`（噪音机器人）、`OSTY`（奥斯提）、`PAELS_LEGION`（佩尔的士兵）、`STABBOT`（戳刺机器人）、`THE_ADVERSARY_MK_ONE`（对手1型）、`THE_ADVERSARY_MK_THREE`（对手3型）、`THE_ADVERSARY_MK_TWO`（对手2型）、`THE_ARM`（手臂）、`THE_BELL`（铃铛）、`THE_DREAMER`（梦者）、`WUPPY`（瓦皮）、`ZAPBOT`（电击机器人）

### 精英遭遇（12 个）

| 遭遇 ID | 里面的怪 |
|---|---|
| `fight BYGONE_EFFIGY_ELITE` | BygoneEffigy 孤像 |
| `fight BYRDONIS_ELITE` | Byrdonis |
| `fight DECIMILLIPEDE_ELITE` | Decimillipede（前中后三节） |
| `fight ENTOMANCER_ELITE` | Entomancer |
| `fight INFESTED_PRISMS_ELITE` | InfestedPrism |
| `fight KNIGHTS_ELITE` | FlailKnight + SpectralKnight + MagiKnight（三骑士） |
| `fight MECHA_KNIGHT_ELITE` | MechaKnight |
| `fight PHANTASMAL_GARDENERS_ELITE` | PhantasmalGardener |
| `fight PHROG_PARASITE_ELITE` | PhrogParasite + Wriggler |
| `fight SKULKING_COLONY_ELITE` | SkulkingColony |
| `fight SOUL_NEXUS_ELITE` | SoulNexus |
| `fight TERROR_EEL_ELITE` | TerrorEel |

### 首领遭遇（12 个）

| 遭遇 ID | 里面的怪 |
|---|---|
| `fight AEONGLASS_BOSS` | Aeonglass |
| `fight CEREMONIAL_BEAST_BOSS` | CeremonialBeast |
| `fight KAISER_CRAB_BOSS` | Crusher + Rocket |
| `fight KNOWLEDGE_DEMON_BOSS` | KnowledgeDemon |
| `fight LAGAVULIN_MATRIARCH_BOSS` | LagavulinMatriarch |
| `fight QUEEN_BOSS` | Queen + TorchHeadAmalgam |
| `fight SOUL_FYSH_BOSS` | SoulFysh |
| `fight TEST_SUBJECT_BOSS` | TestSubject |
| `fight THE_INSATIABLE_BOSS` | TheInsatiable |
| `fight THE_KIN_BOSS` | KinFollower + KinPriest |
| `fight VANTOM_BOSS` | Vantom |
| `fight WATERFALL_GIANT_BOSS` | WaterfallGiant |

> 遭遇 ID 必须是**大写下划线**形式（`KNOWLEDGE_DEMON_BOSS`，不是 `KNOWLEDGEDEMONBOSS`）；记不清就在 `fight ` 后按 Tab 补全。
> `fight` 是跳到一场新战斗，不结算通关流程；要直接通关整局用 `win run`。

## 4. 资源 / 其他常用

| 指令 | 作用 |
|---|---|
| `energy 3` | 本回合能量 +3 |
| `heal 1` / `heal` | 回 1 血 / 回满 |
| `maxhp 100` | 设最大生命 |
| `gold 100` | 加金币（负数扣钱） |
| `draw 5` | 抽 5 张牌 |
| `godmode` | 上帝模式 |
| `instant` | 跳过动画（快速测多场战斗） |
| `stars 5` | 加辉星（非龙裔资源，供参考） |
| `relic add <遗物ID>` / `relic remove <遗物ID>` | 加/删遗物 |
| `potion <药水ID>` | 加药水 |
| `enchant <附魔ID> 0` / `afflict <侵蚀ID> 1 0` | 给手牌加附魔 / 苦难 |
| `unlock all` | 解锁全部内容 |

## 5. 龙裔卡牌 ID 表（共 64 张，当前版本）

| 名称 | 卡牌 ID | 类型 | 费用 | 稀有度 |
|---|---|---|---|---|
| 不灭之焰·鲁布拉卡 | `DRAGONBORN_FIRE_ELEMENTAL_KING` | 能力 | 2 | 稀有 |
| 不灭龙躯 | `DRAGONBORN_UNDYING_DRAGON_BODY` | 能力 | 1 | 罕见 |
| 临时鳞甲 | `DRAGONBORN_TEMP_SCALE_ARMOR` | 技能 | 1 | 普通 |
| 余烬护盾 | `DRAGONBORN_EMBER_SHIELD` | 技能 | 1 | 普通 |
| 余烬收集 | `DRAGONBORN_EMBER_HARVEST` | 能力 | 1 | 罕见 |
| 余烬斩 | `DRAGONBORN_EMBER_SLASH` | 攻击 | 1 | 普通 |
| 余烬重燃 | `DRAGONBORN_EMBER_REKINDLE` | 技能 | 1 | 罕见 |
| 倾巢寻宝 | `DRAGONBORN_COMMAND_VASSALS` | 技能 | 1 | 罕见 |
| 凝神蓄能 | `DRAGONBORN_GATHER_ENERGY` | 技能 | 1 | 初始 |
| 始祖龙息 | `DRAGONBORN_ANCESTRAL_BREATH` | 攻击 | 1 | 稀有 |
| 宝库召回 | `DRAGONBORN_VAULT_TRANSFER` | 技能 | 1 | 稀有 |
| 寻宝直觉 | `DRAGONBORN_TREASURE_INTUITION` | 技能 | 1 | 罕见 |
| 巢穴效应 | `DRAGONBORN_HIVE_EFFECT` | 技能 | 1 | 稀有 |
| 开库取宝 | `DRAGONBORN_SACRIFICE` | 技能 | 1 | 普通 |
| 引燃 | `DRAGONBORN_IGNITE` | 技能 | 0 | 普通 |
| 成神仪式 | `DRAGONBORN_ASCENSION_RITUAL` | 能力 | 3 | 稀有 |
| 扫尾 | `DRAGONBORN_TAIL_SWEEP` | 攻击 | 1 | 普通 |
| 拾荒 | `DRAGONBORN_SCAVENGE` | 技能 | 1 | 普通 |
| 搜刮 | `DRAGONBORN_DRAGON_MIGHT` | 攻击 | 0 | 普通 |
| 搜刮战场 | `DRAGONBORN_SCOUR_BATTLEFIELD` | 技能 | 1 | 罕见 |
| 攻击 | `DRAGONBORN_CLAW_STRIKE` | 攻击 | 1 | 初始 |
| 最后的龙息 | `DRAGONBORN_LAST_BREATH` | 攻击 | 1 | 稀有 |
| 火之君王 | `DRAGONBORN_FIRE_MONARCH` | 能力 | 3 | 稀有 |
| 火势蔓延 | `DRAGONBORN_SPREAD_FIRE` | 技能 | 2 | 稀有 |
| 火焰巨人 | `DRAGONBORN_FLAME_GIANT` | 攻击 | 2 | 罕见 |
| 火舌 | `DRAGONBORN_FIRE_TONGUE` | 攻击 | 1 | 普通 |
| 火蛇 | `DRAGONBORN_FIRE_SNAKE` | 攻击 | 1 | 普通 |
| 灼烧印记 | `DRAGONBORN_BURN_SIGIL` | 能力 | 1 | 罕见 |
| 灼热凝视 | `DRAGONBORN_SCORCHING_GAZE` | 技能 | 1 | 稀有 |
| 灼热血脉 | `DRAGONBORN_BURNING_BLOODLINE` | 技能 | 0 | 罕见 |
| 炽热屏障 | `DRAGONBORN_BLAZING_BARRIER` | 技能 | 2 | 普通 |
| 烈焰印记 | `DRAGONBORN_FLAME_MARK` | 技能 | 1 | 普通 |
| 烈焰吐息 | `DRAGONBORN_FLAME_BREATH` | 攻击 | 2 | 普通 |
| 焚烬回生 | `DRAGONBORN_EMBER_REBIRTH` | 能力 | 2 | 罕见 |
| 焚焰壁垒 | `DRAGONBORN_FLAME_BULWARK` | 技能 | 1 | 罕见 |
| 索取财宝 | `DRAGONBORN_PLUNDER_STRIKE` | 攻击 | 0 | 罕见 |
| 红龙深深吸了口气 | `DRAGONBORN_RED_DRAGON_BREATH` | 攻击 | 2 | 稀有 |
| 苍穹俯冲 | `DRAGONBORN_SKY_DIVE` | 攻击 | 1 | 罕见 |
| 藏宝堆嗅探 | `DRAGONBORN_HOARD_SNIFF` | 能力 | 1 | 罕见 |
| 蜕鳞 | `DRAGONBORN_MOLTING` | 技能 | 2 | 罕见 |
| 让火焰焚烧一切 | `DRAGONBORN_INCINERATE_ALL` | 技能 | 1 | 稀有 |
| 财宝共鸣 | `DRAGONBORN_TREASURE_RESONANCE` | 能力 | 3 | 稀有 |
| 财宝嗅觉 | `DRAGONBORN_TREASURE_SCENT` | 能力 | 1 | 罕见 |
| 财宝馈赠 | `DRAGONBORN_TREASURE_BOUNTY` | 技能 | 1 | 罕见 |
| 贪婪之龙 | `DRAGONBORN_EXPAND_LEGION` | 能力 | 3 | 罕见 |
| 逆鳞 | `DRAGONBORN_REVERSE_SCALE` | 攻击 | 1 | 普通 |
| 防御 | `DRAGONBORN_SCALE_DEFEND` | 技能 | 1 | 初始 |
| 额外吐息 | `DRAGONBORN_BURN_OUT_BREATH` | 技能 | 1 | 稀有 |
| 飞龙在天 | `DRAGONBORN_SKY_ASCENT` | 技能 | 1 | 普通 |
| 骇人威仪 | `DRAGONBORN_DRAGON_AWE` | 技能 | 1 | 罕见 |
| 鳞甲硬化 | `DRAGONBORN_SCALE_HARDENING` | 技能 | 1 | 普通 |
| 龙之宝库 | `DRAGONBORN_DRAGON_VAULT` | 能力 | 2 | 稀有 |
| 龙之财宝 | `DRAGONBORN_DRAGON_TREASURE` | 攻击 | 0 | 稀有 |
| 龙息 | `DRAGONBORN_BREATH` | 攻击 | 1 | 初始 |
| 龙息专精·焚烧 | `DRAGONBORN_MASTERY_SCORCH` | 能力 | 2 | 罕见 |
| 龙息专精·爆裂 | `DRAGONBORN_MASTERY_BURST` | 能力 | 2 | 罕见 |
| 龙息专精·穿透 | `DRAGONBORN_MASTERY_PIERCE` | 能力 | 2 | 罕见 |
| 龙焰洗礼 | `DRAGONBORN_DRAGONFLAME_BAPTISM` | 技能 | 2 | 稀有 |
| 龙牙撕咬 | `DRAGONBORN_DRAGON_FANG_BITE` | 攻击 | 0 | 普通 |
| 龙翼风暴 | `DRAGONBORN_WING_STORM` | 攻击 | 0 | 普通 |
| 龙血沸腾 | `DRAGONBORN_DRAGON_BLOOD_BOIL` | 技能 | 1 | 普通 |
| 龙触法器 | `DRAGONBORN_TREASURE_SENSE` | 技能 | 1 | 罕见 |
| 龙鳞 | `DRAGONBORN_DRAGON_SCALE` | 技能 | 2 | 普通 |
| 龙鳞保养 | `DRAGONBORN_SCALE_MAINTENANCE` | 技能 | 1 | 普通 |

### 财宝卡（127 张）
ID 形如 `TREASURE_XXX`，例如 `card TREASURE_AXEBOT`、`card TREASURE_ARCHITECT`。
财宝卡要和财宝堆/藏宝库相关卡配合测试（用 `card TREASURE_XXX` 直接给手牌最方便）。

### 本版本已删除的 10 张卡（指令会报 Card not found）
`DRAGONBORN_CONSUME_FLAME`（吞食火焰）、`DRAGONBORN_HOARD_ERUPTION`（藏宝堆喷发）、`DRAGONBORN_BLOOD_AWAKENING`（龙血觉醒）、`DRAGONBORN_WORLD_BURN`（焚世）、`DRAGONBORN_DRAGON_WRATH`（龙之愤怒）、`DRAGONBORN_OFFERING_OF_POWER`（献宝淬身）、`DRAGONBORN_LEGION_OVERLORD`（红龙宝库）、`DRAGONBORN_DRAGON_NEST`（龙巢）、`DRAGONBORN_BLOOD_PACT`（龙血契约）、`DRAGONBORN_BURN_SOUL`（灼烧之魂）。

### 常用能力 ID（`power` 指令用）
`DRAGON_ENERGY_POWER`（龙裔能量）、`DRAGON_FORM_POWER`（形态阶段）、`DRAGON_FLIGHT_POWER`（飞行）、`DRAGON_BURN_POWER`（灼烧）、`DRAGON_SCORCH_POWER`（焚烧增幅）、`DRAGON_BURST_POWER`（爆裂增幅）、`DRAGON_PIERCE_POWER`（穿透增幅）、`DRAGON_TEMP_HP_POWER`（临时血量）、`FIRE_MONARCH_POWER`、`ASCENSION_RITE_MARK_POWER`（成神仪式印记）、`DRAGON_BLAZING_BARRIER_POWER`（炽热屏障）、原版能力同样用「类名转大写下划线」的 ID，例如 `strength_power`、`dexterity_power`、`weak_power`、`vulnerable_power`、`poison_power`。
