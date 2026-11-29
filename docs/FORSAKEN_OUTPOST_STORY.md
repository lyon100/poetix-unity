# The Forsaken Outpost: revised story

The demo's story, rewritten so the hero has a reason to be there. Copy it into the Poetix app, then add it to the demo with a sync key.

**Keep these exactly as they are**, because the scene and the demo code use them:
- **Beat names:** every existing beat name. The scene's Dialogue Starters start from five of them, and the constants file has all of them.
- **Variable names:** Gold, Sword Upgraded, Has Ancient Relic, Karma and Gate Open. The HUD, the banners and the gate use them.

**What changes:**
- **New beats:** Intro - Nightfall, and Kael - The Promise.
- **Player Name:** the starting value becomes **Stranger** (it was Vagrant). Three conditions check it; they're marked below.
- **Karma:** it now also comes from a free promise to Kael, so it means "you were kind", not only "you paid".
- **Scenes:** renamed to fit the town. Scene names aren't used by code.

Notation:
- **Narration** is a line with no character.
- `IF` is a condition (all of them must hold).
- `DO` is a result.
- **(no choices)** means the conversation ends after the last line.

---

## Story settings

- **Title:** The Forsaken Outpost
- **Logline:** A hunter comes to the last town before the old tower to find out where its people are vanishing to, and has coin for only one way past the Guardian of the catacombs.
- **Synopsis:** For a month, people in the last town before the old tower have vanished in the night, and every trail ends at the catacombs beneath it. A hunter arrives with a rusty blade and 40 gold to end it. The catacombs are sealed by a Guardian Spirit that lets through only those it judges worthy: those with steel worthy of the dark, or those with a heart that gives without asking. The blacksmith Varek can silver the hunter's blade for 30 gold. Old Kael, whose grandson Tomas was the last one taken, has nothing to sell, but kindness to him is answered. There is coin for only one way through.
- **Elevator pitch:** A short side-scroller showing the Poetix SDK in a real game: three characters, one choice that matters, and a gate the story opens.

## Characters

| Name | Description |
| :--- | :--- |
| Old Hunter Kael | A hunter too old to go down himself. His grandson Tomas was the last one taken. He keeps a fire burning at the edge of town. |
| Blacksmith Varek | The town's blacksmith. Gruff and practical, and the only one who still sells steel to anyone going toward the tower. |
| Guardian Spirit | The sentinel bound to the catacombs beneath the old tower. It lets no one pass who might feed what sleeps below. |

Leave the images as they are.

## Variables

| Name | Type | Starting value | Change |
| :--- | :--- | :--- | :--- |
| Player Name | Text | **Stranger** | was Vagrant |
| Gold | Number | 40 | |
| Has Ancient Relic | True/false | false | |
| Sword Upgraded | True/false | false | |
| Karma | Number | 0 | |
| Reforge Cost | Number | 30 | |
| Offering Cost | Number | 20 | |
| Gate Open | True/false | false | |

## Scenes

| Old name | New name |
| :--- | :--- |
| (new) | Nightfall |
| Campfire Outpost | Kael's Campfire |
| The Sunken Forge | The Forge |
| The Catacombs Gate | The Tower Gate |

---

## Scene: Nightfall

### Intro - Nightfall (new)
1. Narration: *Night falls on the last town before the old tower.*
2. Narration: *For a month, its people have vanished from their beds. Every trail ends at the catacombs beneath the tower.*
3. Narration: *You came to end it. But the way down is sealed, and its Guardian lets no one through unproven.*
4. Narration: *You carry a rusty blade and {{Gold}} gold. Someone in town must know how to get past it.*

(no choices)

---

## Scene: Kael's Campfire

### Kael - Campfire Greeting
1. **Kael:** Sit, {{Player Name}}. This fire's the only warm thing left in this town.
2. **Kael:** You've come about the vanishings. Four gone this month. My grandson Tomas was the last.
   - IF Gate Open is false
3. **Kael:** You've been kind to an old man. Don't let the dark take that from you.
   - IF Karma > 0
   - IF Gate Open is false
4. **Kael:** So the seal is open. Then go, and bring Tomas home if you can.
   - IF Gate Open is true

Choices:
- **How do I get past the Guardian?** → Kael - Explaining the Seal
  - IF Gate Open is false
- **[Give {{Offering Cost}} Gold] You need this more than I do.** → Kael - Gift Received
  - IF Gold >= 20
  - IF Has Ancient Relic is false
  - DO Gold decrease by 20
  - DO Karma increase by 2
- **Not "Stranger". My name is Dawnseeker.** → Kael - Name Revealed
  - IF Player Name = **Stranger** (changed from Vagrant)
  - DO set Player Name to Dawnseeker
- **I'll be on my way.** → (end)

### Kael - Explaining the Seal
1. **Kael:** The Guardian lets no one down there unproven. It weighs what you carry.
2. **Kael:** Steel worthy of the dark, or a heart that gives without asking. One or the other.
3. **Kael:** Varek can silver your blade, if you can pay his price. The other can't be bought.
4. Narration: *Kael stirs the embers with a charred branch, watching the sparks drift toward the tower.*

Choices:
- **I'll find Tomas. I promise.** → Kael - The Promise
  - IF Karma < 1
  - DO Karma increase by 1
- **Thank you, Kael.** → (end)

### Kael - The Promise (new)
1. Narration: *Kael is quiet for a long moment.*
2. **Kael:** Few make promises in this town anymore. Fewer keep them. Thank you, {{Player Name}}.

(no choices)

### Kael - Gift Received
1. **Kael:** For me? Kindness is rare in this town now. You have {{Gold}} gold left.
2. **Kael:** Then take this. It was Tomas's mother's. The Guardian might know its light.
   - DO set Has Ancient Relic to true

Choices:
- **Farewell, Kael.** → (end)

### Kael - Name Revealed
1. **Kael:** Dawnseeker... a good name for a long night. Stand tall, {{Player Name}}.

Choices:
- **Thank you, Kael. Farewell.** → (end)

---

## Scene: The Forge

### Varek - Forge Greeting
1. **Varek:** *CLANG!* *CLANG!* Shut the door, {{Player Name}}, you're letting the night in!
2. **Varek:** Keep that edge clean. Whatever's down there won't fall to dull iron.
   - IF Sword Upgraded is true
3. **Varek:** Going down after the missing, are you? Not with that rusty nail. {{Reforge Cost}} gold and I'll silver it. You carry {{Gold}}.
   - IF Sword Upgraded is false
   - IF Gold >= 30
4. **Varek:** Silvering a blade costs {{Reforge Cost}} gold, and you carry {{Gold}}. Good steel isn't cheap, hunter.
   - IF Sword Upgraded is false
   - IF Gold < 30
5. **Varek:** Gave your coin to old Kael, I hear. Then you'll walk in with a prayer instead of steel.
   - IF Has Ancient Relic is true
   - IF Sword Upgraded is false

Choices:
- **[Pay {{Reforge Cost}} Gold] Silver my blade, Varek.** → Varek - Blade Reforged
  - IF Gold >= 30
  - IF Sword Upgraded is false
  - DO Gold decrease by 30
  - DO set Sword Upgraded to true
- **What's down in the catacombs?** → Varek - Catacombs Lore
- **Farewell, Varek.** → (end)

### Varek - Blade Reforged
1. Narration: *The furnace roars as Varek hammers the glowing steel and works silver into the edge.*
2. **Varek:** There. Silvered and tempered. That edge will cut through the Guardian's wards, and whatever waits behind them.
3. **Varek:** You have {{Gold}} gold left. Not enough for anything else I sell.

Choices:
- **Thank you, Master Smith.** → (end)

### Varek - Catacombs Lore
1. **Varek:** The old tower was built over the town's dead. The Guardian was bound there to keep them resting.
2. **Varek:** This winter, something down there woke up. Since then, people vanish in the night, and their tracks end at the tower.
3. **Varek:** The Guardian lets through only those strong enough, or good enough, to come back out.
4. **Varek:** That amulet of Kael's... the Guardian may simply let you pass.
   - IF Has Ancient Relic is true
5. **Varek:** Bring it steel it can't ignore. Or ask old Kael, if you'd rather walk in with a prayer.
   - IF Has Ancient Relic is false

Choices:
- **Understood.** → (end)

---

## Scene: The Tower Gate

### Guardian - Gate Approach
1. **Guardian:** Halt, hunter. Beyond this point, the air belongs to the dead.
2. **Guardian:** Four souls were taken into the dark below. You will not be the fifth, {{Player Name}}, unless you are worthy.
3. **Guardian:** Come before me when you are ready to be judged.

(no choices)

### Guardian - The Catacombs Gate
1. **Guardian:** The way stands open, {{Player Name}}. Find the lost, and come back into the light.
   - IF Gate Open is true
2. **Guardian:** {{Player Name}}... the winds spoke that name. Let us see if you deserve it.
   - IF Gate Open is false
   - IF Player Name ≠ **Stranger** (changed from Vagrant)
3. **Guardian:** Another hunter, come for the taken. What do you bring me?
   - IF Gate Open is false
   - IF Player Name = **Stranger** (changed from Vagrant)
4. **Guardian:** Something below hungers. Those I let pass unworthy, it keeps.
   - IF Gate Open is false

Choices:
- **[Approach the Seal] Judge me.** → Guardian - Seal Assessment
  - IF Gate Open is false
- **[Read the Runes] Study the inscription on the pillars.** → Guardian - Gate Runes Inspection
  - IF Gate Open is false
- **I am not ready yet.** → Guardian - Turned Back
  - IF Gate Open is false
- **Farewell, Guardian.** → (end)
  - IF Gate Open is true

### Guardian - Gate Runes Inspection
1. Narration: *Runes spiral around the archway, glowing faintly as you trace them.*
2. Narration: *"Steel worthy of the dark, or a heart that gives freely. Only these may pass."*
3. Narration: *Below them, newer scratches: four names. The last one reads TOMAS.*

Choices:
- **[Approach the Seal] Judge me.** → Guardian - Seal Assessment
- **Step back from the archway.** → (end)

### Guardian - Seal Assessment (auto-choice, unchanged logic)
1. Narration: *The barrier ripples as unseen eyes weigh what you carry...*

Choices:
- **(The blade cuts the wards)** → Guardian - Blade Path Victory
  - IF Sword Upgraded is true
- **(The amulet answers)** → Guardian - Amulet Path Victory
  - IF Sword Upgraded is false
  - IF Has Ancient Relic is true
- **(The wards hold)** → Guardian - Turned Back
  - IF Sword Upgraded is false
  - IF Has Ancient Relic is false

### Guardian - Blade Path Victory
1. **Guardian:** Steel worthy of the dark. With a blinding flash, your blade cuts through the wards.
2. **Guardian:** And you made a promise to an old man. Keep it.
   - IF Karma > 0
3. **Guardian:** The stone grinds apart. Go down, {{Player Name}}, and bring them back.
   - DO set Gate Open to true

(no choices)

### Guardian - Amulet Path Victory
1. **Guardian:** The amulet glows. A heart that gives without asking is the one thing the dark cannot keep.
2. **Guardian:** The seal dissolves into starlight. Go down, {{Player Name}}, and bring them back.
   - DO set Gate Open to true

(no choices)

### Guardian - Turned Back
1. **Guardian:** You carry neither steel worthy of the dark nor a heart proven kind. Go back, before it hears you.

(no choices)

### Epilogue - Into the Catacombs
1. Narration: *You step through the archway. Cold air rises from the stairs below.*
2. Narration: *Varek's silvered blade hums in the dark. Whatever took them will have to face it.*
   - IF Sword Upgraded is true
3. Narration: *Kael's amulet glows brighter with each step, as if it knows the way to Tomas.*
   - IF Has Ancient Relic is true
4. Narration: *Far below, something shifts in its sleep.*
5. Narration: *The town fades behind you. The hunt begins.*

(no choices)

---

## After it's in the app

1. **Add it to Unity:** in the app, turn on sync and copy the key. In Unity, use **Tools > Poetix > Add Story from Poetix…**. Don't delete the old `ForsakenOutpost.poetix` yet: the scene's Dialogue Box and Dialogue Starters point at it. Selecting the old file and clicking **Link** only works if the app's story is the same one the file was exported from. A story made fresh in the app is a different story, so linking refuses it. Once the new file is in, I'll point the scene at it and remove the old one.
2. **Constants:** click **Generate** on the story. Two beats are added and nothing is renamed, so the code keeps compiling. The character constants hold IDs, so they change if the story is new; no demo code uses them.
3. **The opening scene:** on the Dialogue Manager, turn on **Play When Scene Starts** and set its starting beat to **Intro - Nightfall**. I can do this, along with the demo README's story section, once the synced file is in.
4. **Check the story:** open the **Issues** tab in the Story Viewer, then play through both endings and the turned-back path.
