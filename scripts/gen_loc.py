import json, pathlib

ROOT = pathlib.Path('DragonbornMod/localization')

cards_zh = {
 "DRAGONBORN_CLAW_STRIKE": ("龙爪击", "造成{Damage:diff()}点伤害。"),
 "DRAGONBORN_SCALE_DEFEND": ("龙鳞防御", "获得{Block:diff()}点[gold]格挡[/gold]。"),
 "DRAGONBORN_BREATH": ("龙息", "造成{Damage:diff()}点伤害。\n施加{DragonBurnPower:diff()}层[gold]灼烧[/gold]。"),
 "DRAGONBORN_GATHER_ENERGY": ("凝神蓄能", "获得{DragonEnergyPower:diff()}点[gold]龙裔能量[/gold]。"),
 "DRAGONBORN_TRIAL_BREATH": ("试炼吐息", "获得{DragonEnergyPower:diff()}点[gold]龙裔能量[/gold]。"),
 "DRAGONBORN_FIRE_TONGUE": ("火舌", "造成{Damage:diff()}点伤害。\n若目标有[gold]灼烧[/gold]，抽1张牌。"),
 "DRAGONBORN_TAIL_SWEEP": ("挿尾", "造成{Damage:diff()}点伤害{HitCount:choose(2):两次|{HitCount:diff()}次}。"),
 "DRAGONBORN_SCALE_HARDENING": ("鳞甲硬化", "获得{Block:diff()}点[gold]格挡[/gold]。\n若你已变身，额外获得2点[gold]格挡[/gold]。"),
 "DRAGONBORN_BLOOD_BOIL": ("血脉沸腾", "获得{DragonEnergyPower:diff()}点[gold]龙裔能量[/gold]。"),
 "DRAGONBORN_REVERSE_SCALE": ("逆鳞", "造成{Damage:diff()}点伤害。\n若你已变身，获得2点[gold]龙裔能量[/gold]。"),
 "DRAGONBORN_BLOOD_AWAKENING": ("龙血觉醒", "每回合首次打出带标签的牌时，额外获得{BloodAwakeningPower:diff()}点[gold]龙裔能量[/gold]。"),
 "DRAGONBORN_MOLTING": ("蜕鳞", "获得{DragonEnergyPower:diff()}点[gold]龙裔能量[/gold]，抽{Cards:diff()}张牌。\n若你已变身，额外获得2点[gold]龙裔能量[/gold]。"),
 "DRAGONBORN_BLOOD_PACT": ("龙血契约", "每当你变身时，抽2张牌并获得1点能量。\n你的变身阈值降低2点。"),
 "DRAGONBORN_IGNITE": ("引燃", "施加{DragonBurnPower:diff()}层[gold]灼烧[/gold]。"),
 "DRAGONBORN_FLAME_BREATH": ("烈焰吐息", "造成{Damage:diff()}点伤害。\n施加{DragonBurnPower:diff()}层[gold]灼烧[/gold]。"),
 "DRAGONBORN_SEARING_SCALES": ("炽热鳞片", "获得等同于目标[gold]灼烧[/gold]层数的[gold]格挡[/gold]（最多{Cap:diff()}点）。"),
 "DRAGONBORN_SPREAD_FIRE": ("火势蔓延", "将目标一半的[gold]灼烧[/gold]层数（向下取整，最多5层）施加给其他所有敌人。"),
 "DRAGONBORN_EMBER_REKINDLE": ("余烬重燃", "立即触发一次目标的[gold]灼烧[/gold]（不衰减）。"),
 "DRAGONBORN_BURN_OUT_BREATH": ("燃尽之息", "对所有敌人施加{DragonBurnPower:diff()}层[gold]灼烧[/gold]，并立即触发一次。"),
 "DRAGONBORN_DRAGON_MIGHT": ("搜刮", "从宝库随机将1张财宝卡加入手牌。\n若宝库为空，抽1张牌。"),
 "DRAGONBORN_DRAGON_ROAR": ("龙威咆哮", "对所有敌人施加{WeakPower:diff()}层[gold]虚弱[/gold]。\n从宝库随机将1张财宝卡加入手牌。"),
 "DRAGONBORN_SACRIFICE": ("开库取宝", "抽取宝库中最先获得的1张财宝卡，并抽1张牌。"),
 "DRAGONBORN_COMMAND_VASSALS": ("倾巢寻宝", "从宝库随机将2张财宝卡加入手牌。"),
 "DRAGONBORN_EXPAND_LEGION": ("贪婪之龙", "每回合开始时，从宝库随机将{ExpandLegionPower:diff()}张财宝卡加入手牌。"),
 "DRAGONBORN_DRAGON_VAULT": ("龙之宝库", "你的财宝卡效果数值+{DragonVaultPower:diff()}。"),
 "DRAGONBORN_RED_DRAGON_BREATH": ("红龙之息", "只能在[gold]红龙形态[/gold]打出。\n造成{Damage:diff()}点伤害。\n施加{DragonBurnPower:diff()}层[gold]灼烧[/gold]。"),
 "DRAGONBORN_SKY_DIVE": ("苍穹俯冲", "只能在[gold]红龙形态[/gold]打出。\n消耗1层[gold]飞行[/gold]，造成{Damage:diff()}点伤害，抽1张牌。"),
 "DRAGONBORN_WING_STORM": ("龙翼风暴", "只能在[gold]红龙形态[/gold]打出。\n对所有敌人造成{Damage:diff()}点伤害，你每有1层[gold]飞行[/gold]便额外造成1点。"),
 "DRAGONBORN_RED_DRAGON_DREAD": ("红龙威压", "只能在[gold]红龙形态[/gold]打出。\n对所有敌人施加{DragonBurnPower:diff()}层[gold]灼烧[/gold]和{WeakPower:diff()}层[gold]虚弱[/gold]，并从宝库随机将1张财宝卡加入手牌。"),
 "DRAGONBORN_LEGION_OVERLORD": ("红龙宝库", "只能在[gold]红龙形态[/gold]打出。\n每当你从宝库获得财宝卡时，额外随机获得1张。"),
 "DRAGONBORN_ANCESTRAL_BREATH": ("始祖龙息", "造成{Damage:diff()}点伤害。\n施加{DragonBurnPower:diff()}层[gold]灼烧[/gold]。\n获得{DragonEnergyPower:diff()}点[gold]龙裔能量[/gold]。"),
}

cards_en = {
 "DRAGONBORN_CLAW_STRIKE": ("Claw Strike", "Deal {Damage:diff()} damage."),
 "DRAGONBORN_SCALE_DEFEND": ("Scale Defend", "Gain {Block:diff()} [gold]Block[/gold]."),
 "DRAGONBORN_BREATH": ("Dragon Breath", "Deal {Damage:diff()} damage.\nApply {DragonBurnPower:diff()} [gold]Burn[/gold]."),
 "DRAGONBORN_GATHER_ENERGY": ("Focus Energy", "Gain {DragonEnergyPower:diff()} [gold]Dragon Energy[/gold]."),
 "DRAGONBORN_TRIAL_BREATH": ("Trial Breath", "Gain {DragonEnergyPower:diff()} [gold]Dragon Energy[/gold]."),
 "DRAGONBORN_FIRE_TONGUE": ("Fire Tongue", "Deal {Damage:diff()} damage.\nIf the target has [gold]Burn[/gold], draw 1 card."),
 "DRAGONBORN_TAIL_SWEEP": ("Tail Sweep", "Deal {Damage:diff()} damage {HitCount:choose(2):twice|{HitCount:diff()} times}."),
 "DRAGONBORN_SCALE_HARDENING": ("Scale Hardening", "Gain {Block:diff()} [gold]Block[/gold].\nIf transformed, gain 2 more [gold]Block[/gold]."),
 "DRAGONBORN_BLOOD_BOIL": ("Blood Boil", "Gain {DragonEnergyPower:diff()} [gold]Dragon Energy[/gold]."),
 "DRAGONBORN_REVERSE_SCALE": ("Reverse Scale", "Deal {Damage:diff()} damage.\nIf transformed, gain 2 [gold]Dragon Energy[/gold]."),
 "DRAGONBORN_BLOOD_AWAKENING": ("Blood Awakening", "The first tagged card you play each turn grants {BloodAwakeningPower:diff()} additional [gold]Dragon Energy[/gold]."),
 "DRAGONBORN_MOLTING": ("Molting", "Gain {DragonEnergyPower:diff()} [gold]Dragon Energy[/gold] and draw {Cards:diff()} cards.\nIf transformed, gain 2 more [gold]Dragon Energy[/gold]."),
 "DRAGONBORN_BLOOD_PACT": ("Blood Pact", "Whenever you transform, draw 2 cards and gain 1 Energy.\nYour transformation thresholds are reduced by 2."),
 "DRAGONBORN_IGNITE": ("Ignite", "Apply {DragonBurnPower:diff()} [gold]Burn[/gold]."),
 "DRAGONBORN_FLAME_BREATH": ("Flame Breath", "Deal {Damage:diff()} damage.\nApply {DragonBurnPower:diff()} [gold]Burn[/gold]."),
 "DRAGONBORN_SEARING_SCALES": ("Searing Scales", "Gain [gold]Block[/gold] equal to the target's [gold]Burn[/gold] (max {Cap:diff()})."),
 "DRAGONBORN_SPREAD_FIRE": ("Spread Fire", "Apply half of the target's [gold]Burn[/gold] (rounded down, max 5) to all other enemies."),
 "DRAGONBORN_EMBER_REKINDLE": ("Ember Rekindle", "Trigger the target's [gold]Burn[/gold] once without decay."),
 "DRAGONBORN_BURN_OUT_BREATH": ("Burnout Breath", "Apply {DragonBurnPower:diff()} [gold]Burn[/gold] to ALL enemies and trigger it once."),
 "DRAGONBORN_DRAGON_MIGHT": ("Loot", "Add a random Treasure card from your Vault to your hand.\nIf your Vault is empty, draw 1 card."),
 "DRAGONBORN_DRAGON_ROAR": ("Dragon Roar", "Apply {WeakPower:diff()} [gold]Weak[/gold] to ALL enemies.\nAdd a random Treasure card from your Vault to your hand."),
 "DRAGONBORN_SACRIFICE": ("Open the Vault", "Take the oldest Treasure card in your Vault into your hand and draw 1 card."),
 "DRAGONBORN_COMMAND_VASSALS": ("Ransack", "Add 2 random Treasure cards from your Vault to your hand."),
 "DRAGONBORN_EXPAND_LEGION": ("Greedy Dragon", "At the start of each turn, add {ExpandLegionPower:diff()} random Treasure card(s) from your Vault to your hand."),
 "DRAGONBORN_DRAGON_VAULT": ("Dragon Vault", "Your Treasure cards’ values are increased by {DragonVaultPower:diff()}."),
 "DRAGONBORN_RED_DRAGON_BREATH": ("Red Dragon Breath", "Can only be played in [gold]Red Dragon Form[/gold].\nDeal {Damage:diff()} damage.\nApply {DragonBurnPower:diff()} [gold]Burn[/gold]."),
 "DRAGONBORN_SKY_DIVE": ("Sky Dive", "Can only be played in [gold]Red Dragon Form[/gold].\nSpend 1 [gold]Flight[/gold], deal {Damage:diff()} damage and draw 1 card."),
 "DRAGONBORN_WING_STORM": ("Wing Storm", "Can only be played in [gold]Red Dragon Form[/gold].\nDeal {Damage:diff()} damage to ALL enemies, plus 1 for each [gold]Flight[/gold] you have."),
 "DRAGONBORN_RED_DRAGON_DREAD": ("Red Dragon Dread", "Can only be played in [gold]Red Dragon Form[/gold].\nApply {DragonBurnPower:diff()} [gold]Burn[/gold] and {WeakPower:diff()} [gold]Weak[/gold] to ALL enemies, then add a random Treasure card from your Vault to your hand."),
 "DRAGONBORN_LEGION_OVERLORD": ("Red Dragon Vault", "Can only be played in [gold]Red Dragon Form[/gold].\nWhenever you gain a Treasure card from your Vault, gain 1 more at random."),
 "DRAGONBORN_ANCESTRAL_BREATH": ("Ancestral Breath", "Deal {Damage:diff()} damage.\nApply {DragonBurnPower:diff()} [gold]Burn[/gold].\nGain {DragonEnergyPower:diff()} [gold]Dragon Energy[/gold]."),
}

powers_zh = {
 "DRAGON_ENERGY_POWER": ("龙裔能量", "通过带标签的牌积攒的能量。累计达到8点变身半人半龙，达到20点变身红龙。\n红龙形态后溢出的龙裔能量每回合最多3点转为格挡。"),
 "DRAGON_FORM_POWER": ("红龙形态", "当前形态阶段。\n阶段1：每回合开始时将[gold]飞行[/gold]恢复至基础2层；攻击命中施加灼烧。\n阶段2：每回合开始时将[gold]飞行[/gold]恢复至基础3层；带灼烧的牌触发余烬扩散。"),
 "DRAGON_BURN_POWER": ("灼烧", "角色回合结束时，立即受到等同层数的伤害（无视格挡）。\n灼烧不会自行衰减，且没有层数上限。"),
 "DRAGON_FLIGHT_POWER": ("飞行", "只要拥有飞行层数，受到的攻击伤害减半。\n每个敌方回合首次受到攻击后消耗1层，不会在回合结束时消失。\n已变身时，每回合开始时恢复至当前形态的基础层数（阶段1为2层，阶段2为3层），不会累加。"),
 "EMBER_MARK_POWER": ("余烬标记", "本回合因余烬获得的灼烧层数。"),
 "OVERFLOW_TRACKER_POWER": ("龙能溢出", "本回合龙能转化为格挡的计数。"),
 "EXPAND_LEGION_POWER": ("贪婪之龙", "每回合开始时，从宝库随机将等量财宝卡加入手牌。"),
 "DRAGON_VAULT_POWER": ("龙之宝库", "你的财宝卡效果数值+1。"),
 "LEGION_OVERLORD_POWER": ("红龙宝库", "每当你从宝库获得财宝卡时，额外随机获得1张。"),
 "BLOOD_AWAKENING_POWER": ("龙血觉醒", "每回合首次打出带标签的牌时，额外获得龙裔能量。"),
 "BLOOD_PACT_POWER": ("龙血契约", "每当变身时抽2张牌并获得1点能量。\n变身阈值降低2点。"),
}

powers_en = {
 "DRAGON_ENERGY_POWER": ("Dragon Energy", "Accumulated by tagged cards. At 8 you become Half-Dragon; at 20 you become a Red Dragon.\nIn Red Dragon Form, up to 3 overflow Dragon Energy per turn becomes Block."),
 "DRAGON_FORM_POWER": ("Red Dragon Form", "Your current form stage.\nStage 1: restore [gold]Flight[/gold] to its base of 2 at each turn start; attacks apply Burn.\nStage 2: restore [gold]Flight[/gold] to its base of 3 at each turn start; Burn-tagged cards trigger Ember spread."),
 "DRAGON_BURN_POWER": ("Burn", "At the end of the player\u2019s turn, immediately takes damage equal to its Burn stacks (ignores Block).\nBurn does not decay and has no stack limit."),
 "DRAGON_FLIGHT_POWER": ("Flight", "While you have Flight, attack damage you receive is halved.\nThe first attack received each enemy turn consumes 1 stack; Flight is not removed at end of turn.\nWhile transformed, Flight is restored to your form’s base (2 in Stage 1, 3 in Stage 2) at each turn start instead of stacking."),
 "EMBER_MARK_POWER": ("Ember Mark", "Burn stacks gained from Ember this turn."),
 "OVERFLOW_TRACKER_POWER": ("Overflow", "Dragon Energy converted to Block this turn."),
 "EXPAND_LEGION_POWER": ("Greedy Dragon", "At the start of each turn, add that many random Treasure cards from your Vault to your hand."),
 "DRAGON_VAULT_POWER": ("Dragon Vault", "Your Treasure cards\u2019 values +1."),
 "LEGION_OVERLORD_POWER": ("Red Dragon Vault", "Whenever you gain a Treasure card from your Vault, gain 1 more at random."),
 "BLOOD_AWAKENING_POWER": ("Blood Awakening", "The first tagged card you play each turn grants extra Dragon Energy."),
 "BLOOD_PACT_POWER": ("Blood Pact", "Whenever you transform, draw 2 cards and gain 1 Energy.\nTransformation thresholds reduced by 2."),
}

relics_zh = {
 "DRAGONBORN_BLOOD_AMULET": ("龙血护符", "战斗开始时获得1点[gold]龙裔能量[/gold]。\n每回合首次打出带标签的牌时，额外获得1点[gold]龙裔能量[/gold]。", "红龙的余温仍在护符中跳动。"),
 "DRAGONBORN_ANCIENT_DRAGON_SOUL": ("远古龙魂", "战斗开始时获得2点[gold]龙裔能量[/gold]。\n每回合前两张带标签的牌各额外获得1点[gold]龙裔能量[/gold]。\n你的变身阈值降低2点。", "古老的红龙之魂仍在低语。"),
 "DRAGONBORN_EMBER_BOX": ("炭火匣", "你向原本没有[gold]灼烧[/gold]的敌人施加[gold]灼烧[/gold]时，额外施加1层。", "打开时会嗝出一小股硫磺味的烟。"),
 "DRAGONBORN_EVERBURNING_BRAZIER": ("不熄的炭盆", "回合结束时，对所有敌人施加1层[gold]灼烧[/gold]。", "不知道烧的是什么，但永远烧不完。"),
 "DRAGONBORN_WIND_FEATHER_CLOAK": ("风羽披风", "回合开始时恢复[gold]飞行[/gold]后，额外获得1层[gold]飞行[/gold]。", "风从鳞片的缝隙间升起来。"),
 "DRAGONBORN_TAMING_COLLAR": ("寻宝护符", "购买财宝卡的费用降低1点（3→2）。", "再珍贵的宝藏，也认得回家的路。"),
 "DRAGONBORN_SKY_WING": ("苍穹之翼", "你的基础[gold]飞行[/gold]层数额外+1（阶段1为3层，阶段2为4层）。", "天穹本身就是我的领地。"),
 "DRAGONBORN_RED_DRAGON_HEART": ("红龙之心", "你的变身阈值各降低2点。", "它跳动的每一下都在催促血脉觉醒。"),
 "DRAGONBORN_SPOILS_THRONE": ("战利品王座", "战斗胜利时，额外获得1点[gold]财宝能量[/gold]。", "坐上去的人都成了它的一部分。"),
 "DRAGONBORN_IMMORTAL_EMBER": ("不灭余火", "每场战斗一次：你进入红龙形态时，对所有敌人施加4层[gold]灼烧[/gold]并立即触发一次。", "余烬从不真正睡去。"),
 "DRAGONBORN_ALCHEMIST_BLOOD_VIAL": ("炼金龙血瓶", "战斗开始时获得3点[gold]龙裔能量[/gold]。\n每场战斗首次变身时抽2张牌。", "标签上写着：请勿摇匀。"),
}

relics_en = {
 "DRAGONBORN_BLOOD_AMULET": ("Blood Amulet", "At combat start, gain 1 [gold]Dragon Energy[/gold].\nThe first tagged card you play each turn grants 1 extra [gold]Dragon Energy[/gold].", "The warmth of a red dragon still beats within."),
 "DRAGONBORN_ANCIENT_DRAGON_SOUL": ("Ancient Dragon Soul", "At combat start, gain 2 [gold]Dragon Energy[/gold].\nThe first two tagged cards you play each turn each grant 1 extra [gold]Dragon Energy[/gold].\nYour transformation thresholds are reduced by 2.", "An ancient red soul keeps whispering."),
 "DRAGONBORN_EMBER_BOX": ("Ember Box", "When you apply [gold]Burn[/gold] to an enemy that had none, apply 1 additional stack.", "It belches sulfurous smoke when opened."),
 "DRAGONBORN_EVERBURNING_BRAZIER": ("Everburning Brazier", "At the end of your turn, apply 1 [gold]Burn[/gold] to ALL enemies.", "No one knows what it burns, but it never runs out."),
 "DRAGONBORN_WIND_FEATHER_CLOAK": ("Windfeather Cloak", "After Flight is restored at the start of your turn, gain 1 additional [gold]Flight[/gold].", "Wind rises between the scales."),
 "DRAGONBORN_TAMING_COLLAR": ("Treasure Charm", "Treasure cards cost 1 less to buy (3 -> 2).", "Even the rarest hoard knows its way home."),
 "DRAGONBORN_SKY_WING": ("Skywing", "Your base [gold]Flight[/gold] is increased by 1 (3 in Stage 1, 4 in Stage 2).", "The sky itself is my domain."),
 "DRAGONBORN_RED_DRAGON_HEART": ("Red Dragon Heart", "Your transformation thresholds are reduced by 2.", "Every beat urges the bloodline to wake."),
 "DRAGONBORN_SPOILS_THRONE": ("Throne of Spoils", "After combat, gain 1 additional [gold]Treasure Energy[/gold].", "Everyone who sits on it becomes part of it."),
 "DRAGONBORN_IMMORTAL_EMBER": ("Immortal Ember", "Once per combat, when you enter Red Dragon Form: apply 4 [gold]Burn[/gold] to ALL enemies and trigger it once.", "The embers never truly sleep."),
 "DRAGONBORN_ALCHEMIST_BLOOD_VIAL": ("Alchemist's Blood Vial", "At combat start, gain 3 [gold]Dragon Energy[/gold].\nThe first time you transform each combat, draw 2 cards.", "Label reads: do not shake."),
}

keywords_zh = {
 "DRAGON_ENERGY": ("龙裔能量", "通过带标签的牌积攒。累计达到8点变身半人半龙，达到20点变身红龙。\n红龙形态后溢出的龙裔能量每回合最多3点转为格挡。"),
 "DRAGON_BURN": ("灼烧", "角色回合结束时，立即受到等同层数的伤害（无视格挡）。不会自行衰减，没有层数上限。"),
 "DRAGON_FLIGHT": ("飞行", "每层使下一次受到的攻击伤害减半。每次受到攻击后消耗1层，不会在回合结束时消失。\n已变身时，每回合开始时恢复至基础层数（阶段1为2层，阶段2为3层），不会累加。"),
 "DRAGON_TREASURE": ("财宝", "战斗中从宝库抽取或随机获得财宝卡。财宝卡不进入卡组，多带保留与消耗。\n战斗结束后在搜刮环节拾取财宝卡：花3点财宝能量存入藏宝库。"),
 "DRAGON_MIGHT": ("财宝", "战斗中从宝库抽取或随机获得财宝卡。财宝卡不进入卡组，多带保留与消耗。\n战斗结束后可用财宝能量购买本场怪物的专属财宝卡。"),
 "DRAGON_TREASURE_ENERGY": ("财宝能量", "龙裔跨关卡累积的资源，初始5点。\n战斗结束后的搜刮环节获得：普通战斗+1，精英与首领+2。\n在搜刮环节拾取怪物财宝卡时花费3点，存入藏宝库。"),
 "DRAGON_VAULT": ("藏宝库", "存放龙裔所有财宝卡的宝库，财宝卡不会进入卡组。\n战斗中部分卡牌可从宝库抽取或随机获得财宝卡。\n点击顶部藏宝库图标可查看已收藏的财宝卡。"),}
keywords_en = {
 "DRAGON_ENERGY": ("Dragon Energy", "Gathered by tagged cards. At 8 you become Half-Dragon; at 20 you become a Red Dragon.\nIn Red Dragon Form, up to 3 overflow Dragon Energy per turn becomes Block."),
 "DRAGON_BURN": ("Burn", "At the end of the player\u2019s turn, immediately takes damage equal to its stacks (ignores Block). Does not decay and has no stack limit."),
 "DRAGON_FLIGHT": ("Flight", "Each stack halves the next attack\u2019s damage. Each attack received consumes 1 stack, not removed at end of turn.\nWhile transformed, restored to base Flight (2 in Stage 1, 3 in Stage 2) at each turn start instead of stacking."),
 "DRAGON_TREASURE": ("Treasure", "Draw or randomly gain Treasure cards from your Vault in combat. They never enter your deck and mostly have Retain and Exhaust.\nAfter combat, take Treasure cards in the loot screen and spend 3 Treasure Energy to store them in your Vault."),
 "DRAGON_MIGHT": ("Treasure", "Draw or randomly gain Treasure cards from your Vault in combat. They never enter your deck and mostly have Retain and Exhaust.\nAfter combat, spend Treasure Energy to buy the Treasure cards of monsters you fought."),
 "DRAGON_TREASURE_ENERGY": ("Treasure Energy", "A cross-stage resource for the Dragonborn, starting at 5.\nGained in the post-combat loot screen: +1 from normal combats, +2 from elites and bosses.\nSpend 3 to take a monster\u2019s Treasure card from the loot screen into your Vault."),
 "DRAGON_VAULT": ("Vault", "Stores all of the Dragonborn\u2019s Treasure cards. Treasure cards never enter your deck.\nSome cards draw or randomly gain Treasure cards from the Vault in combat.\nClick the Vault icon in the top bar to view your collection."),}


potions_zh = {
 "DRAGONBORN_BLOOD_POTION": ("龙血药剂", "获得3点[gold]龙裔能量[/gold]。"),
 "DRAGONBORN_FLAME_POTION": ("烈焰药剂", "对所有敌人施加4层[gold]灼烧[/gold]。"),
 "DRAGONBORN_WING_POTION": ("龙翼药剂", "获得2层[gold]飞行[/gold]。"),
 "DRAGONBORN_GREED_POTION": ("贪婪药剂", "获得2点[gold]财宝能量[/gold]（跨关卡保留）。"),
}
potions_en = {
 "DRAGONBORN_BLOOD_POTION": ("Blood Potion", "Gain 3 [gold]Dragon Energy[/gold]."),
 "DRAGONBORN_FLAME_POTION": ("Flame Potion", "Apply 4 [gold]Burn[/gold] to ALL enemies."),
 "DRAGONBORN_WING_POTION": ("Wing Potion", "Gain 2 [gold]Flight[/gold]."),
 "DRAGONBORN_GREED_POTION": ("Greed Potion", "Gain 2 [gold]Treasure Energy[/gold] (persists across floors)."),
}

char_zh = {
 "DRAGONBORN.title": "龙裔",
 "DRAGONBORN.shortTitle": "龙裔",
 "DRAGONBORN.titleObject": "龙裔",
 "DRAGONBORN.description": "流着红龙之血的半龙人。\n积攒龙裔能量，从半人半龙觉醒为完整的红龙，以灼烧、飞行与财宝统御碾过敌阵。",
 "DRAGONBORN.pronounSubject": "他",
 "DRAGONBORN.pronounObject": "他",
 "DRAGONBORN.pronounPossessive": "他的",
 "DRAGONBORN.possessiveAdjective": "他的",
 "DRAGONBORN.bestiaryQuote": "这条龙的血脉，我记住了。",
 "DRAGONBORN.cardsModifierTitle": "龙裔卡牌",
 "DRAGONBORN.cardsModifierDescription": "龙裔的卡牌现在会出现在奖励和商店中。",
 "DRAGONBORN.eventDeathPrevention": "我的血脉还未燃尽。",
 "DRAGONBORN.unlockText": "解锁龙裔",
 "DRAGONBORN.aromaPrinciple": "[sine][red]烈火会记住每一个名字。[/red][/sine]",
 "DRAGONBORN.goldMonologue": "[sine]财宝？不过是战利品的零头。[/sine]",
 "DRAGONBORN.banter.alive.endTurnPing": "快点。",
 "DRAGONBORN.banter.dead.endTurnPing": "……"
}

char_en = {
 "DRAGONBORN.title": "Dragonborn",
 "DRAGONBORN.shortTitle": "Dragonborn",
 "DRAGONBORN.titleObject": "Dragonborn",
 "DRAGONBORN.description": "A half-dragon with red dragon blood.\nGather Dragon Energy to awaken from Half-Dragon into a full Red Dragon, and overwhelm foes with Burn, Flight and collected Treasure.",
 "DRAGONBORN.pronounSubject": "he",
 "DRAGONBORN.pronounObject": "him",
 "DRAGONBORN.pronounPossessive": "his",
 "DRAGONBORN.possessiveAdjective": "his",
 "DRAGONBORN.bestiaryQuote": "I will remember this bloodline.",
 "DRAGONBORN.cardsModifierTitle": "Dragonborn Cards",
 "DRAGONBORN.cardsModifierDescription": "Dragonborn cards now appear in rewards and shops.",
 "DRAGONBORN.eventDeathPrevention": "My bloodline is not yet spent.",
 "DRAGONBORN.unlockText": "Unlock Dragonborn",
 "DRAGONBORN.aromaPrinciple": "[sine][red]Flames remember every name.[/red][/sine]",
 "DRAGONBORN.goldMonologue": "[sine]Treasure? Merely a fraction of the spoils.[/sine]",
 "DRAGONBORN.banter.alive.endTurnPing": "Hurry up.",
 "DRAGONBORN.banter.dead.endTurnPing": "..."
}

def write_lang(lang, cards, powers, relics, keywords, chars, potions):
    d = ROOT / lang
    d.mkdir(parents=True, exist_ok=True)
    def dump(name, obj):
        (d / (name + '.json')).write_text(json.dumps(obj, ensure_ascii=False, indent=2, sort_keys=True), encoding='utf-8')
    cards_flat = {k + '.title': v[0] for k, v in cards.items()} | {k + '.description': v[1] for k, v in cards.items()}
    treasure_file = pathlib.Path('scripts/treasure_cards_loc.json')
    if treasure_file.exists():
        treasure = json.loads(treasure_file.read_text(encoding='utf-8'))
        cards_flat |= treasure.get('zh' if lang == 'zhs' else 'en', {})
    dump('cards', cards_flat)
    dump('potions', {k + '.title': v[0] for k, v in potions.items()} | {k + '.description': v[1] for k, v in potions.items()})
    if lang == 'zhs':
        dump('dragonborn_rewards', {'TREASURE_ENERGY': '财宝能量 +{Amount}', 'TREASURE_CARD': '将财宝卡「{CardName}」存入藏宝库（花费{Cost}点财宝能量）'})
    else:
        dump('dragonborn_rewards', {'TREASURE_ENERGY': 'Treasure Energy +{Amount}', 'TREASURE_CARD': 'Store Treasure card \"{CardName}\" in your Vault (costs {Cost} Treasure Energy)'})
    dump('powers', {k + '.title': v[0] for k, v in powers.items()} | {k + '.description': v[1] for k, v in powers.items()})
    dump('relics', {k + '.title': v[0] for k, v in relics.items()} | {k + '.description': v[1] for k, v in relics.items()} | {k + '.flavor': v[2] for k, v in relics.items()})
    dump('card_keywords', {k + '.title': v[0] for k, v in keywords.items()} | {k + '.description': v[1] for k, v in keywords.items()})
    dump('characters', chars)

write_lang('zhs', cards_zh, powers_zh, relics_zh, keywords_zh, char_zh, potions_zh)
write_lang('eng', cards_en, powers_en, relics_en, keywords_en, char_en, potions_en)
print('generated')
