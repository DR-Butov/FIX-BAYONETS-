"""Writes src/server/config/quests.json and quest_locales.json: the five Jaeger bayonet quests (texts from Квесты.txt).

The quests are in the game's format. Two lists are filled in by the server at load and stand here as tokens:
"$bayonets" (every bayonet of config/hosts.json) and "$nightVision" (night-vision and thermal devices and scopes).
Ids: 666978626179710000 + quest (2 hex) + kind (2 hex) + number (2 hex). The client (src/client/QuestRules.cs) knows the
condition ids of quests 1 and 2-5: keep them in step.

Run: python tools/make_quests.py   (no game files needed)
"""
import json
import os

ROOT = os.path.join(os.path.dirname(__file__), "..", "src", "server", "config")

JAEGER = "5c0647fdd443bc2504c2d371"
ACQUAINTANCE = "5d24b81486f77439c92d6ba8"
ROUBLES = "5449016a4bdc2d6f028b456f"
TOZ_SKS = "574d967124597745970e7c94"
OP_SKS = "587e02ff24597743df3deaeb"
SKS_BAYONET = "6669786261796f6e6574736b"
GAME_MODES = ["regular", "pve"]

# The SKS's default preset (globals ItemPresets 58dffce486f77409f40f8162), ids replaced per use.
SKS_PRESET = [
    (TOZ_SKS, None, None, {"FireMode": {"FireMode": "single"}, "Repairable": {"Durability": 100, "MaxDurability": 100}}),
    ("574dad8024597745964bf05c", 0, "mod_stock", None),
    ("634f02331f9f536910079b51", 0, "mod_barrel", None),
    ("634f04d82e5def262d0b30c6", 2, "mod_mount_000", None),
    ("634f02d7517ccc8a960fc744", 3, "mod_gas_block", None),
    ("634f08a21f9f536910079b5a", 4, "mod_mount_000", None),
    ("574db213245977459a2f3f5d", 3, "mod_sight_rear", None),
    ("587df3a12459772c28142567", 0, "mod_magazine", None),
    ("634f05ca517ccc8a960fc748", 0, "mod_reciever", None),
]

# All maps but Factory: the Eagle-Owl quest's list, and the Labyrinth.
MAPS_NO_FACTORY = ["Lighthouse", "Sandbox", "Sandbox_high", "bigmap", "Interchange", "laboratory", "Shoreline", "Woods",
                   "RezervBase", "TarkovStreets", "Labyrinth"]

BOSSES = ["bossBoar", "bossBully", "bossGluhar", "bossKilla", "bossKillaAgro", "bossKnight", "bossKojaniy",
          "bossKolontay", "bossPartisan", "bossSanitar", "bossTagilla", "bossTagillaAgro", "bossZryachiy",
          "followerBigPipe", "followerBirdEye"]


def mid(quest, kind, n=0):
    return f"666978626179710000{quest:02x}{kind:02x}{n:02x}"


def quest_id(q):
    return mid(q, 0)


# Condition ids the client checks.
HANDOVER_CONDITION = mid(1, 0x10)


def kills_id(q):
    return mid(q, 0x12)


class Rewards:
    def __init__(self, q):
        self.q = q
        self.n = 0
        self.items_n = 0

    def _base(self, kind):
        self.n += 1
        return {"availableInGameEditions": [], "gameMode": GAME_MODES, "id": mid(self.q, kind, self.n),
                "isHidden": False, "unknown": False}

    def experience(self, value):
        r = self._base(0x30)
        r.update(type="Experience", value=value)
        return r

    def standing(self, value):
        r = self._base(0x30)
        r.update(type="TraderStanding", target=JAEGER, value=value)
        return r

    def skill(self, skill, levels):
        r = self._base(0x30)
        r.update(type="Skill", target=skill, value=levels * 100)  # the server gives 100 points per level
        return r

    def _item_id(self):
        self.items_n += 1
        return mid(self.q, 0x40 + self.items_n // 256, self.items_n % 256)

    def item(self, tpl, count=1, fir=True, unknown=False, kind=0x30, stack=False):
        """count separate items, or one stack of count (money)."""
        r = self._base(kind)
        items = []
        for _ in range(1 if stack else count):
            upd = {"StackObjectsCount": count if stack else 1}
            if fir:
                upd["SpawnedInSession"] = True
            items.append({"_id": self._item_id(), "_tpl": tpl, "upd": upd})
        r.update(type="Item", findInRaid=fir, isEncoded=False, items=items, target=items[-1]["_id"], value=count,
                 unknown=unknown)
        return r

    def money(self, roubles):
        return self.item(ROUBLES, roubles, fir=False, stack=True)

    def sks(self, fir, kind=0x30):
        r = self._base(kind)
        ids = [self._item_id() for _ in SKS_PRESET]
        items = []
        for i, (tpl, parent, slot, upd) in enumerate(SKS_PRESET):
            it = {"_id": ids[i], "_tpl": tpl}
            if parent is not None:
                it["parentId"] = ids[parent]
                it["slotId"] = slot
            u = dict(upd or {})
            if i == 0:
                u["StackObjectsCount"] = 1
                if fir:
                    u["SpawnedInSession"] = True
            if u:
                it["upd"] = u
            items.append(it)
        r.update(type="Item", findInRaid=fir, isEncoded=False, items=items, target=ids[0], value=1)
        return r


def counter(q, value, subconditions, one_session=False, kind="Elimination"):
    return {"completeInSeconds": 0, "conditionType": "CounterCreator",
            "counter": {"conditions": subconditions, "id": mid(q, 0x11)},
            "doNotResetIfCounterCompleted": False, "dynamicLocale": False, "globalQuestCounterId": "",
            "id": mid(q, 0x10), "index": 0, "isNecessary": False, "isResetOnConditionFailed": False,
            "oneSessionOnly": one_session, "parentId": "", "type": kind, "value": value, "visibilityConditions": []}


def kills(q, target, weapon, savage_role=None, daytime=None):
    return {"bodyPart": [], "compareMethod": ">=", "conditionType": "Kills",
            "daytime": daytime or {"from": 0, "to": 0},
            "distance": {"compareMethod": ">=", "value": 0}, "dynamicLocale": False,
            "enemyEquipmentExclusive": [], "enemyEquipmentInclusive": [], "enemyHealthEffects": [],
            "id": kills_id(q), "resetOnSessionEnd": False, "savageRole": savage_role or [], "target": target,
            "value": 1, "weapon": weapon, "weaponCaliber": [], "weaponModsExclusive": [], "weaponModsInclusive": []}


def no_night_vision(q):
    return {"IncludeNotEquippedItems": False, "conditionType": "Equipment", "dynamicLocale": False,
            "equipmentExclusive": "$nightVision", "equipmentInclusive": [], "id": mid(q, 0x13)}


def location(q, maps):
    return {"conditionType": "Location", "dynamicLocale": False, "id": mid(q, 0x14), "target": maps}


def after_quest(q, prev):
    return {"availableAfter": 0, "conditionType": "Quest", "dispersion": 0, "dynamicLocale": False,
            "globalQuestCounterId": "", "id": mid(q, 0x20, 1), "index": 0, "parentId": "", "status": [4],
            "target": prev, "visibilityConditions": []}


def first_quest_start():
    """After Jaeger's "Acquaintance" only: no level, loyalty 1 (Jaeger's start)."""
    return [
        {"availableAfter": 0, "conditionType": "Quest", "dispersion": 0, "dynamicLocale": False,
         "globalQuestCounterId": "", "id": mid(1, 0x20, 1), "index": 0, "parentId": "", "status": [4],
         "target": ACQUAINTANCE, "visibilityConditions": []},
    ]


def handover_sks():
    p = {"compareMethod": ">=", "value": 0}
    return {"baseAccuracy": p, "conditionType": "WeaponAssembly", "containsItems": [SKS_BAYONET],
            "durability": p, "dynamicLocale": False, "effectiveDistance": p, "emptyTacticalSlot": p,
            "ergonomics": p, "globalQuestCounterId": "", "hasItemFromCategory": [], "height": p,
            "id": HANDOVER_CONDITION, "index": 0, "isEncoded": False, "magazineCapacity": p, "maxDurability": 100,
            "minDurability": 0, "muzzleVelocity": p, "onlyFoundInRaid": True, "parentId": "", "recoil": p,
            "target": [TOZ_SKS, OP_SKS], "value": 1, "visibilityConditions": [], "weight": p, "width": p}


def quest(q, image, finish, start, success, started=None, kind="Elimination"):
    qid = quest_id(q)
    key = lambda k: f"{qid} {k}"
    return {
        "QuestName": f"Fix Bayonets {q}", "_id": qid,
        "acceptPlayerMessage": key("acceptPlayerMessage"), "acceptanceAndFinishingSource": "eft",
        "arenaLocations": [], "canShowNotificationsInGame": True,
        "changeQuestMessageText": key("changeQuestMessageText"), "completePlayerMessage": key("completePlayerMessage"),
        "conditions": {"AvailableForFinish": finish, "AvailableForStart": start, "Fail": []},
        "declinePlayerMessage": key("declinePlayerMessage"), "description": key("description"),
        "failMessageText": key("failMessageText"), "gameModes": [], "image": f"/files/quest/icon/{image}",
        "instantComplete": False, "isKey": False, "location": "any", "name": key("name"), "note": key("note"),
        "progressSource": "eft", "rankingModes": [], "restartable": False,
        "rewards": {"Fail": [], "Started": started or [], "Success": success},
        "secretQuest": False, "side": "Pmc", "startedMessageText": key("startedMessageText"), "status": 0,
        "successMessageText": key("successMessageText"), "traderId": JAEGER, "type": kind,
    }


def build():
    quests = []

    r = Rewards(1)
    quests.append(quest(1, "5bc9fab686f7742a90020769.jpg", [handover_sks()], first_quest_start(),
                        [r.experience(5000), r.standing(0.01), r.money(80000)], kind="WeaponAssembly"))

    r = Rewards(2)
    started = [r.sks(fir=False, kind=0x31), r.item(SKS_BAYONET, fir=False, kind=0x31)]
    quests.append(quest(2, "5bc481ec86f7740c8649a4f1.jpg",
                        [counter(2, 3, [kills(2, "Any", [SKS_BAYONET])])], [after_quest(2, quest_id(1))],
                        [r.experience(10000), r.standing(0.02), r.money(100000), r.sks(fir=True),
                         r.item(SKS_BAYONET), r.skill("Strength", 2)], started=started))

    r = Rewards(3)
    quests.append(quest(3, "5d67b5ca86f7744dcc5e2f88.jpg",
                        [counter(3, 5, [kills(3, "Any", "$bayonets", daytime={"from": 21, "to": 4}),
                                        no_night_vision(3), location(3, MAPS_NO_FACTORY)])],
                        [after_quest(3, quest_id(2))],
                        [r.experience(15000), r.standing(0.02), r.money(120000), r.skill("CovertMovement", 3),
                         r.item("5c0696830db834001d23f5da"), r.item("67586af7036d7f3da60c3612")]))

    r = Rewards(4)
    quests.append(quest(4, "5d67bb8486f7744dcc5e2fb1.jpg",
                        [counter(4, 3, [kills(4, "AnyPmc", "$bayonets"), location(4, MAPS_NO_FACTORY)],
                                 one_session=True)],
                        [after_quest(4, quest_id(3))],
                        [r.experience(20000), r.standing(0.03), r.money(150000), r.skill("Melee", 3),
                         r.item("62a091170b9d3c46de5b6cf2"), r.item("5755383e24597772cb798966", 2, unknown=True)]))

    r = Rewards(5)
    quests.append(quest(5, "63a93845813bba58a50c9e95.jpg",
                        [counter(5, 1, [kills(5, "Savage", "$bayonets", savage_role=BOSSES)])],
                        [after_quest(5, quest_id(4))],
                        [r.experience(25000), r.standing(0.05), r.money(200000),
                         r.item("5780cf7f2459777de4559322"), r.skill("Melee", 5),
                         r.item("5bc9c377d4351e3bac12251b", 2), r.item("6389c8c5dbfd5e4b95197e6b"),
                         r.item("57347d3d245977448f7b7f61", unknown=True)]))
    return quests


# Texts: name, description, condition, success (Jaeger's line on completion).
TEXTS = {
    1: {
        "ru": ("Пуля — дура... (Часть 1)",
               "Ну здравствуй, боец. Мысль ко мне пришла одна интересная. Вот ты же книжки читал разные или хотя бы в школе учился? Знаешь же поговорку такую: \"Пуля - дура, штык - молодец\"? Много мы с тобой уже навыков отработали, а до рукопашного боя до сих пор не доходили. Вот представь, что при перестрелке у тебя вдруг закончились патроны или автомат сломался - всякое, в общем, случиться может. А враг твой учуял, что ты беззащитным стал, да и идет тебя добивать уже. Вот что ты делать будешь? Убегать нельзя - подстрелят, а автомат отложить и достать нож тоже не вариант - слишком много времени займёт - да и коротковат он - у противника преимущество будет. Но вот штыком ты с расстояния проткнуть сможешь, да и не будет оппонент скорее всего ожидать такого приёма, в наше-то современное время. Правда, сам-то я подобного добра не имею, зато слышал, что Прапор откуда-то ещё старые советские штыки для СКС откопал и теперь продаёт - найди-ка мне один такой вместе с оружием, да принеси, а я уж посмотрю, на что он годен. Да только тащи не от перекупов каких-нибудь, а с поля боя добытый - боец всяко лучше за своим снаряжением следить будет.",
               "Найти в рейде и передать ТОЗ СКС или ОП СКС с примкнутым штык-ножом",
               "Нашёл? Отлично, давай сюда, погляжу, что с ним сделать можно."),
        "en": ("The Bullet Is a Fool... (Part 1)",
               "Well, hello there, soldier. An interesting thought came to me. You've read books, or at least gone to school, right? Then you know the old saying: \"The bullet is a fool, the bayonet is a fine fellow.\" We've drilled plenty of skills together, but we never got to hand-to-hand combat. Now picture this: in the middle of a firefight you run out of ammo or your rifle jams - anything can happen. Your enemy smells that you're defenseless and comes to finish you off. What do you do? You can't run - they'll shoot you. Putting the rifle down and drawing a knife won't work either - takes too long, and the knife is too short, the other guy has the advantage. But a bayonet lets you stab him from a distance, and he most likely won't expect such a move in our modern times. True, I don't have anything like that myself, but I heard Prapor dug up some old Soviet SKS bayonets from somewhere and now sells them. Find me one of those together with the rifle and bring it here, and I'll see what it's good for. Only don't drag it from some resellers - bring one taken on the battlefield. A fighter looks after his gear better that way.",
               "Find in raid and hand over a TOZ SKS or OP-SKS with a fixed bayonet",
               "Found one? Great, hand it over, I'll see what can be done with it."),
    },
    2: {
        "ru": ("...Штык - молодец! (Часть 2)",
               "Эх, тьфу, китайские всё это подделки, а Прапору видать всё равно, что толкать - что наше, что не наше... Ладно, не поделаешь ничего, да и штык вроде тоже ничего - я его немного подточил, так что колоть он теперь будет куда лучше. В общем, перейдем теперь к основному этапу нашей тренировки. Покажи, что с любым оружием способен обращаться, даже с холодным, заколи трёх врагов - не важно каких, хоть вояк опытных, хоть бандитов пьяных, для начала достаточно этого будет.",
               "Используя штык-нож на ТОЗ СКС или ОП СКС, убить 3 любые цели",
               "Ну что, опробовал новый инструмент? Да не бурчи, вижу, что раз живой, то клинок эффективным оказался. Можешь пока что перевести дух, да и мне одним делом заняться надобно."),
        "en": ("...The Bayonet Is a Fine Fellow! (Part 2)",
               "Ugh, pfft, it's all Chinese knockoffs, and Prapor clearly doesn't care what he pushes - ours or not ours... Well, nothing to be done about it, and the bayonet seems decent enough - I sharpened it a bit, so it will stab much better now. Anyway, let's move on to the main stage of our training. Show me you can handle any weapon, even a blade: stab three enemies - doesn't matter who, seasoned soldiers or drunk bandits, that will do for a start.",
               "Eliminate 3 targets of any kind with a bayonet fixed to a TOZ SKS or OP-SKS",
               "So, tried out the new tool? Don't grumble, I can see that since you're alive, the blade did its job. You can catch your breath for now, and I've got some business to attend to myself."),
    },
    3: {
        "ru": ("Пуля обманет, а штык не выдаст.",
               "Фух, заходи, парень, присаживайся. Трудный денек выдался, да? Все меньше и меньше я понимаю, что в этом городе происходит, да не о том речь. Ты же солдат опытный, с глушителями разными воевал, да? Ага, тогда ты должен знать, что даже самый совершенный глушитель тебя полностью не укроет - пулю всё равно слышно будет, да и прибор больно капризный, а вот от штыка таких подлостей ждать не стоит. Надобно тебе теперь научиться скрытно с ним обращаться. Одолей несколько врагов затемно, чтобы никто из них ничего заподозрить не мог. Заодно искусству настоящей охоты научишься и инстикты твои мы потренируем.",
               "Убить 5 любых целей примкнутым штык-ножом в период с 21:00 по 05:00 без ПНВ и тепловизоров (исключая Завод)",
               "Поздравляю с удачной охотой, парень - видишь теперь, что вопрос не только стрельбой решить можно? Вот и славно, отдохни пока да сил наберись."),
        "en": ("The Bullet Will Deceive, the Bayonet Won't Betray",
               "Phew, come in, lad, have a seat. Rough day, huh? I understand less and less of what's going on in this city, but that's not what I want to talk about. You're an experienced soldier, you've fought with all kinds of suppressors, right? Aha, then you should know that even the most perfect suppressor won't hide you completely - the bullet can still be heard, and the thing is awfully finicky. A bayonet won't pull such dirty tricks on you. Now you need to learn to use it stealthily. Take down several enemies after dark, so that none of them suspects a thing. Along the way you'll learn the art of real hunting, and we'll train your instincts too.",
               "Eliminate 5 targets of any kind with a fixed bayonet between 21:00 and 05:00 without using any NVGs or thermal sights (excluding Factory)",
               "Congratulations on a good hunt, lad - you see now that shooting isn't the only way to settle things? That's good, rest for now and gather your strength."),
    },
    4: {
        "ru": ("Штык невелик, а посадишь трёх на штык.",
               "Привет, солдат, проходи. Вижу, хмурый ты что-то, видать, все еще к моей затее обучить тебя штыковому искусству скептически относишься. А зря, полезное это дело, а главное - не такое уж и сложное в освоении - мы с тобой уже почти закончили мастерству этому обучаться. Финальные штрихи, так сказать, остались. В общем, докажи мне, что ты со штыком обращаться научился, одолей им сразу трёх врагов за одну вылазку - причем в этот раз только таких же солдат опытных, а не мародёров, которые не знают за какой конец автомат схватить.",
               "Убить 3 операторов ЧВК примкнутым штык-ножом в одном рейде (исключая Завод)",
               "Ну ты и устроил им там, даже до меня слухи дошли - теперь тебя ещё сильнее будет местная шваль бояться. Держи награду."),
        "en": ("The Bayonet Is Small, Yet Three Fit on It",
               "Hello, soldier, come in. I see you're gloomy - must still be skeptical about my idea of teaching you the art of the bayonet. You shouldn't be, it's a useful thing, and most of all, not that hard to master - we've almost finished learning this craft. Just the final touches left, so to speak. So, prove to me that you've learned to handle a bayonet: take down three enemies with it in a single outing - and this time only experienced soldiers like yourself, not looters who don't know which end of a rifle to hold.",
               "Eliminate 3 PMC operatives with a fixed bayonet in one raid (excluding Factory)",
               "Well, you sure gave them hell, even I heard the rumors - now the local scum will fear you even more. Here's your reward."),
    },
    5: {
        "ru": ("Враг перед русским штыком — что мышь перед орлом.",
               "Ну что же, не ожидал я от тебя таких успехов, боец, не ожидал. Смог ты старика удивить - думал сдашься уже или на пулю шальную наткнешься, но нет, вот ты - стоишь передо мной. Уж больше нечему мне учить тебя, да что и говорить, это ты скоро меня обучать сможешь. В прочем ладно, осталось тебе финальное испытание - нужно штыком крупного зверя одолеть. Не бойся, я наградой не обижу, да и с испытаниями своими от тебя отстану, так как выполнив мою просьбу покажешь, что никто лучше тебя не умеет со штыком в Таркове обращаться.",
               "Убить любого босса примкнутым штык-ножом",
               "Ну вот и всё, солдат, выучился ты новому навыку, верю, что поможет он тебе сильно в деле твоём."),
        "en": ("Before the Russian Bayonet, the Enemy Is a Mouse Before an Eagle",
               "Well now, I didn't expect such success from you, soldier, I really didn't. You managed to surprise an old man - I thought you'd give up or run into a stray bullet, but no, here you are, standing in front of me. There's nothing more I can teach you; truth be told, soon you'll be the one teaching me. Anyway, one final trial remains - you need to take down big game with a bayonet. Don't worry, I won't skimp on the reward, and I'll leave you alone with my trials, because by doing this you'll show that no one in Tarkov handles a bayonet better than you.",
               "Eliminate any boss with a fixed bayonet",
               "Well, that's it, soldier, you've learned a new skill. I believe it will help you a lot in your work."),
    },
}


def locales(quests):
    out = {"ru": {}, "en": {}}
    for q, by_lang in TEXTS.items():
        qid = quest_id(q)
        condition_id = quests[q - 1]["conditions"]["AvailableForFinish"][0]["id"]
        for lang, (name, description, condition, success) in by_lang.items():
            t = out[lang]
            t[f"{qid} name"] = name
            t[f"{qid} description"] = description
            t[f"{qid} startedMessageText"] = description
            t[f"{qid} successMessageText"] = success
            for k in ("note", "failMessageText", "acceptPlayerMessage", "declinePlayerMessage",
                      "completePlayerMessage", "changeQuestMessageText"):
                t[f"{qid} {k}"] = ""
            t[condition_id] = condition
    return out


def main():
    quests = build()
    with open(os.path.join(ROOT, "quests.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(quests, f, ensure_ascii=False, indent=2)
        f.write("\n")
    with open(os.path.join(ROOT, "quest_locales.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(locales(quests), f, ensure_ascii=False, indent=2)
        f.write("\n")
    print("quests:", [q["_id"] for q in quests])
    print("handover condition:", HANDOVER_CONDITION)
    print("kill conditions:", [kills_id(q) for q in range(2, 6)])


if __name__ == "__main__":
    main()
