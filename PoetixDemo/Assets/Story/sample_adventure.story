{
  "formatVersion": 1,
  "story": {
    "_id": "66d00001a1b2c3d4e5f60001",
    "title": "The Forsaken Outpost",
    "logline": "A lone vagrant navigates an ancient hollow outpost guarded by an ancient seal.",
    "synopsis": "In the shadow of the weeping cliffs, a lone traveler must acquire either the Blacksmith's reforged blade or the Hunter's blessing to break the Catacombs seal.",
    "elevatorPitch": "A 2D side-scroller narrative showcasing multi-NPC questlines, dynamic text interpolation {{var}}, and state branching.",
    "thumbnail": "",
    "characters": [
      {
        "id": "66d02001a1b2c3d4e5f60001",
        "name": "Old Hunter Kael",
        "description": "A weary wanderer resting by a guttering campfire.",
        "img": "kael_portrait"
      },
      {
        "id": "66d02001a1b2c3d4e5f60002",
        "name": "Blacksmith Varek",
        "description": "A gruff blacksmith hammering away in the Sunken Forge.",
        "img": "varek_portrait"
      },
      {
        "id": "66d02001a1b2c3d4e5f60003",
        "name": "Guardian Spirit",
        "description": "An ethereal sentinel guarding the sealed entrance to the deep catacombs.",
        "img": "guardian_portrait"
      }
    ],
    "blackboard": [
      {
        "id": "66d03001a1b2c3d4e5f60001",
        "name": "Player Name",
        "type": "string",
        "value": "Vagrant"
      },
      {
        "id": "66d03001a1b2c3d4e5f60002",
        "name": "Gold",
        "type": "number",
        "value": 40
      },
      {
        "id": "66d03001a1b2c3d4e5f60003",
        "name": "Has Ancient Relic",
        "type": "boolean",
        "value": false
      },
      {
        "id": "66d03001a1b2c3d4e5f60004",
        "name": "Sword Upgraded",
        "type": "boolean",
        "value": false
      },
      {
        "id": "66d03001a1b2c3d4e5f60005",
        "name": "Karma",
        "type": "number",
        "value": 0
      },
      {
        "id": "66d03001a1b2c3d4e5f60006",
        "name": "Reforge Cost",
        "type": "number",
        "value": 30
      },
      {
        "id": "66d03001a1b2c3d4e5f60007",
        "name": "Offering Cost",
        "type": "number",
        "value": 10
      }
    ],
    "scenes": [
      {
        "id": "66d01001a1b2c3d4e5f60001",
        "name": "Campfire Outpost"
      },
      {
        "id": "66d01001a1b2c3d4e5f60002",
        "name": "The Sunken Forge"
      },
      {
        "id": "66d01001a1b2c3d4e5f60003",
        "name": "The Catacombs Gate"
      }
    ],
    "enableVoiceover": false,
    "enableCharacters": true,
    "enableI18n": false,
    "createdAt": 1760211737130,
    "updatedAt": 1760818830351,
    "deletedAt": null
  },
  "beats": [
    {
      "_id": "66d04001a1b2c3d4e5f60001",
      "name": "Kael - Campfire Greeting",
      "autoChoice": false,
      "storyId": "66d00001a1b2c3d4e5f60001",
      "sceneId": "66d01001a1b2c3d4e5f60001",
      "coords": {
        "x": 100,
        "y": 100
      },
      "size": {
        "width": 220,
        "height": 160
      },
      "lines": [
        {
          "id": "66d05001a1b2c3d4e5f60001",
          "txt": "Greetings, {{Player Name}}. Warm your hands by the embers.",
          "characterId": "66d02001a1b2c3d4e5f60001",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        },
        {
          "id": "66d05001a1b2c3d4e5f60018",
          "txt": "The embers burn with quiet warmth when a generous soul draws near.",
          "characterId": "66d02001a1b2c3d4e5f60001",
          "logic": "&&",
          "conditions": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60005",
              "operator": ">",
              "value": 0
            }
          ],
          "results": [],
          "order": "a1"
        },
        {
          "id": "66d05001a1b2c3d4e5f60002",
          "txt": "Few dare venture into this hollow anymore. You still carry {{Gold}} gold pieces with you.",
          "characterId": "66d02001a1b2c3d4e5f60001",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a2"
        }
      ],
      "choices": [
        {
          "id": "66d06001a1b2c3d4e5f60001",
          "txt": "Why is the road ahead blocked?",
          "nextBeatId": "66d04001a1b2c3d4e5f60002",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        },
        {
          "id": "66d06001a1b2c3d4e5f60002",
          "txt": "Take {{Offering Cost}} gold for your hospitality, old man.",
          "nextBeatId": "66d04001a1b2c3d4e5f60003",
          "logic": "&&",
          "conditions": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60002",
              "operator": ">=",
              "value": 10
            }
          ],
          "results": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60002",
              "action": "decrement",
              "value": 10
            },
            {
              "storyVarId": "66d03001a1b2c3d4e5f60005",
              "action": "increment",
              "value": 2
            }
          ],
          "order": "a1"
        },
        {
          "id": "66d06001a1b2c3d4e5f60014",
          "txt": "'Vagrant' is merely what the wardens called me. Remember me as Dawnseeker.",
          "nextBeatId": "66d04001a1b2c3d4e5f60011",
          "logic": "&&",
          "conditions": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60001",
              "operator": "==",
              "value": "Vagrant"
            }
          ],
          "results": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60001",
              "action": "set",
              "value": "Dawnseeker"
            }
          ],
          "order": "a2"
        },
        {
          "id": "66d06001a1b2c3d4e5f60003",
          "txt": "I'll be on my way.",
          "nextBeatId": "",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a3"
        }
      ],
      "createdAt": 1760211754121,
      "updatedAt": 1762196990893,
      "deletedAt": null
    },
    {
      "_id": "66d04001a1b2c3d4e5f60002",
      "name": "Kael - Explaining the Seal",
      "autoChoice": false,
      "storyId": "66d00001a1b2c3d4e5f60001",
      "sceneId": "66d01001a1b2c3d4e5f60001",
      "coords": {
        "x": 360,
        "y": 50
      },
      "size": {
        "width": 220,
        "height": 160
      },
      "lines": [
        {
          "id": "66d05001a1b2c3d4e5f60003",
          "txt": "The ancient Guardian Spirit seals the catacombs. Only a warrior with a reinforced blade or pure spirit may enter.",
          "characterId": "66d02001a1b2c3d4e5f60001",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        },
        {
          "id": "66d05001a1b2c3d4e5f60004",
          "txt": "Seek Blacksmith Varek down in the Sunken Forge if you need your weapon tempered.",
          "characterId": "66d02001a1b2c3d4e5f60001",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a1"
        },
        {
          "id": "66d05001a1b2c3d4e5f60028",
          "txt": "*Kael stirs the dying embers with a charred branch, watching sparks drift into the bitter mountain wind.*",
          "characterId": "",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a2"
        }
      ],
      "choices": [
        {
          "id": "66d06001a1b2c3d4e5f60004",
          "txt": "Thank you for the guidance.",
          "nextBeatId": "",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        }
      ],
      "createdAt": 1760211754122,
      "updatedAt": 1762196990894,
      "deletedAt": null
    },
    {
      "_id": "66d04001a1b2c3d4e5f60003",
      "name": "Kael - Gift Received",
      "autoChoice": false,
      "storyId": "66d00001a1b2c3d4e5f60001",
      "sceneId": "66d01001a1b2c3d4e5f60001",
      "coords": {
        "x": 360,
        "y": 250
      },
      "size": {
        "width": 220,
        "height": 160
      },
      "lines": [
        {
          "id": "66d05001a1b2c3d4e5f60005",
          "txt": "Such generosity is rare in these dark lands! You now have {{Gold}} gold left.",
          "characterId": "66d02001a1b2c3d4e5f60001",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        },
        {
          "id": "66d05001a1b2c3d4e5f60006",
          "txt": "Take this ancient amulet I found in the hollows. The Guardian might recognize its light.",
          "characterId": "66d02001a1b2c3d4e5f60001",
          "logic": "&&",
          "conditions": [],
          "results": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60003",
              "action": "set",
              "value": true
            }
          ],
          "order": "a1"
        }
      ],
      "choices": [
        {
          "id": "66d06001a1b2c3d4e5f60005",
          "txt": "Farewell, Kael.",
          "nextBeatId": "",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        }
      ],
      "createdAt": 1760211754123,
      "updatedAt": 1762196990895,
      "deletedAt": null
    },
    {
      "_id": "66d04001a1b2c3d4e5f60004",
      "name": "Varek - Forge Greeting",
      "autoChoice": false,
      "storyId": "66d00001a1b2c3d4e5f60001",
      "sceneId": "66d01001a1b2c3d4e5f60002",
      "coords": {
        "x": 640,
        "y": 100
      },
      "size": {
        "width": 220,
        "height": 160
      },
      "lines": [
        {
          "id": "66d05001a1b2c3d4e5f60007",
          "txt": "*CLANG!* *CLANG!* Don't just stand there letting the cold in, {{Player Name}}!",
          "characterId": "66d02001a1b2c3d4e5f60002",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        },
        {
          "id": "66d05001a1b2c3d4e5f60020",
          "txt": "You look light on coin, wanderer. Good steel isn't cheap.",
          "characterId": "66d02001a1b2c3d4e5f60002",
          "logic": "&&",
          "conditions": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60002",
              "operator": "<",
              "value": 30
            }
          ],
          "results": [],
          "order": "a1"
        },
        {
          "id": "66d05001a1b2c3d4e5f60021",
          "txt": "Keep that edge clean. The dark beneath has a taste for dull iron.",
          "characterId": "66d02001a1b2c3d4e5f60002",
          "logic": "&&",
          "conditions": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60004",
              "operator": "==",
              "value": true
            }
          ],
          "results": [],
          "order": "a2"
        },
        {
          "id": "66d05001a1b2c3d4e5f60008",
          "txt": "I can reforge that rusty nail of yours into a razor edge. It costs {{Reforge Cost}} gold coins. You carry {{Gold}}.",
          "characterId": "66d02001a1b2c3d4e5f60002",
          "logic": "&&",
          "conditions": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60004",
              "operator": "==",
              "value": false
            }
          ],
          "results": [],
          "order": "a3"
        }
      ],
      "choices": [
        {
          "id": "66d06001a1b2c3d4e5f60006",
          "txt": "[Pay {{Reforge Cost}} Gold] Reforge my blade, Varek.",
          "nextBeatId": "66d04001a1b2c3d4e5f60005",
          "logic": "&&",
          "conditions": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60002",
              "operator": ">=",
              "value": 30
            },
            {
              "storyVarId": "66d03001a1b2c3d4e5f60004",
              "operator": "==",
              "value": false
            }
          ],
          "results": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60002",
              "action": "decrement",
              "value": 30
            },
            {
              "storyVarId": "66d03001a1b2c3d4e5f60004",
              "action": "set",
              "value": true
            }
          ],
          "order": "a0"
        },
        {
          "id": "66d06001a1b2c3d4e5f60007",
          "txt": "Can you tell me about the catacombs?",
          "nextBeatId": "66d04001a1b2c3d4e5f60006",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a1"
        },
        {
          "id": "66d06001a1b2c3d4e5f60008",
          "txt": "I cannot afford that right now.",
          "nextBeatId": "",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a2"
        }
      ],
      "createdAt": 1760211754124,
      "updatedAt": 1762196990896,
      "deletedAt": null
    },
    {
      "_id": "66d04001a1b2c3d4e5f60005",
      "name": "Varek - Blade Reforged",
      "autoChoice": false,
      "storyId": "66d00001a1b2c3d4e5f60001",
      "sceneId": "66d01001a1b2c3d4e5f60002",
      "coords": {
        "x": 900,
        "y": 50
      },
      "size": {
        "width": 220,
        "height": 160
      },
      "lines": [
        {
          "id": "66d05001a1b2c3d4e5f60022",
          "txt": "",
          "characterId": "66d02001a1b2c3d4e5f60002",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        },
        {
          "id": "66d05001a1b2c3d4e5f60009",
          "txt": "*The furnace blazes as Varek strikes the anvil.* There! Tempered in dragon-oil.",
          "characterId": "66d02001a1b2c3d4e5f60002",
          "logic": "&&",
          "conditions": [],
          "results": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60004",
              "action": "set",
              "value": true
            }
          ],
          "order": "a1"
        },
        {
          "id": "66d05001a1b2c3d4e5f60010",
          "txt": "You have {{Gold}} gold remaining. That blade can now pierce the spirit wards at the gate.",
          "characterId": "66d02001a1b2c3d4e5f60002",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a2"
        }
      ],
      "choices": [
        {
          "id": "66d06001a1b2c3d4e5f60009",
          "txt": "Thank you, Master Smith.",
          "nextBeatId": "",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        }
      ],
      "createdAt": 1760211754125,
      "updatedAt": 1762196990897,
      "deletedAt": null
    },
    {
      "_id": "66d04001a1b2c3d4e5f60006",
      "name": "Varek - Catacombs Lore",
      "autoChoice": false,
      "storyId": "66d00001a1b2c3d4e5f60001",
      "sceneId": "66d01001a1b2c3d4e5f60002",
      "coords": {
        "x": 900,
        "y": 250
      },
      "size": {
        "width": 220,
        "height": 160
      },
      "lines": [
        {
          "id": "66d05001a1b2c3d4e5f60011",
          "txt": "The Guardian is not evil—it's a test of resolve. It protects the realm from whatever lurks underneath.",
          "characterId": "66d02001a1b2c3d4e5f60002",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        },
        {
          "id": "66d05001a1b2c3d4e5f60027",
          "txt": "I see the ancient relic at your hip and the kindness in your eyes. Legend says the Guardian yields willingly to such purity.",
          "characterId": "66d02001a1b2c3d4e5f60002",
          "logic": "&&",
          "conditions": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60005",
              "operator": ">=",
              "value": 2
            },
            {
              "storyVarId": "66d03001a1b2c3d4e5f60003",
              "operator": "==",
              "value": true
            }
          ],
          "results": [],
          "order": "a1"
        }
      ],
      "choices": [
        {
          "id": "66d06001a1b2c3d4e5f60010",
          "txt": "Understood.",
          "nextBeatId": "",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        }
      ],
      "createdAt": 1760211754126,
      "updatedAt": 1762196990898,
      "deletedAt": null
    },
    {
      "_id": "66d04001a1b2c3d4e5f60007",
      "name": "Guardian - The Catacombs Gate",
      "autoChoice": false,
      "storyId": "66d00001a1b2c3d4e5f60001",
      "sceneId": "66d01001a1b2c3d4e5f60003",
      "coords": {
        "x": 1180,
        "y": 100
      },
      "size": {
        "width": 220,
        "height": 160
      },
      "lines": [
        {
          "id": "66d05001a1b2c3d4e5f60023",
          "txt": "The whispering winds foretold a dawnbearer... Welcome, {{Player Name}}.",
          "characterId": "66d02001a1b2c3d4e5f60003",
          "logic": "&&",
          "conditions": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60001",
              "operator": "!=",
              "value": "Vagrant"
            }
          ],
          "results": [],
          "order": "a0"
        },
        {
          "id": "66d05001a1b2c3d4e5f60012",
          "txt": "Mortal wanderer... {{Player Name}}... what business brings you to the Gate of Shadows?",
          "characterId": "66d02001a1b2c3d4e5f60003",
          "logic": "&&",
          "conditions": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60001",
              "operator": "==",
              "value": "Vagrant"
            }
          ],
          "results": [],
          "order": "a1"
        }
      ],
      "choices": [
        {
          "id": "66d06001a1b2c3d4e5f60011",
          "txt": "[Approach Wards] Present yourself to the ancient seal.",
          "nextBeatId": "66d04001a1b2c3d4e5f60012",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        },
        {
          "id": "66d06001a1b2c3d4e5f60016",
          "txt": "[Seek Sanctuary] Channel the peaceful warmth of your spirit.",
          "nextBeatId": "66d04001a1b2c3d4e5f60013",
          "logic": "&&",
          "conditions": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60005",
              "operator": ">=",
              "value": 2
            }
          ],
          "results": [],
          "order": "a1"
        },
        {
          "id": "66d06001a1b2c3d4e5f60013",
          "txt": "I am not ready to face what lies ahead.",
          "nextBeatId": "66d04001a1b2c3d4e5f60010",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a2"
        },
        {
          "id": "66d06001a1b2c3d4e5f60027",
          "txt": "[Inspect Inscription] Examine the ancient runes etched into the archway pillars.",
          "nextBeatId": "66d04001a1b2c3d4e5f60014",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a3"
        }
      ],
      "createdAt": 1760211754127,
      "updatedAt": 1762196990899,
      "deletedAt": null
    },
    {
      "_id": "66d04001a1b2c3d4e5f60008",
      "name": "Guardian - Relic Path Victory",
      "autoChoice": false,
      "storyId": "66d00001a1b2c3d4e5f60001",
      "sceneId": "66d01001a1b2c3d4e5f60003",
      "coords": {
        "x": 1440,
        "y": 0
      },
      "size": {
        "width": 220,
        "height": 160
      },
      "lines": [
        {
          "id": "66d05001a1b2c3d4e5f60013",
          "txt": "The amulet glows with radiant warmth. The heart of {{Player Name}} is proven pure.",
          "characterId": "66d02001a1b2c3d4e5f60003",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        },
        {
          "id": "66d05001a1b2c3d4e5f60014",
          "txt": "The seal dissolves peacefully into starlight. Step forward into destiny, traveler.",
          "characterId": "66d02001a1b2c3d4e5f60003",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a1"
        }
      ],
      "choices": [],
      "createdAt": 1760211754128,
      "updatedAt": 1762196990900,
      "deletedAt": null
    },
    {
      "_id": "66d04001a1b2c3d4e5f60009",
      "name": "Guardian - Blade Path Victory",
      "autoChoice": false,
      "storyId": "66d00001a1b2c3d4e5f60001",
      "sceneId": "66d01001a1b2c3d4e5f60003",
      "coords": {
        "x": 1440,
        "y": 180
      },
      "size": {
        "width": 220,
        "height": 160
      },
      "lines": [
        {
          "id": "66d05001a1b2c3d4e5f60015",
          "txt": "Such keen steel! With a blinding flash, your blade cuts through the ancient wards.",
          "characterId": "66d02001a1b2c3d4e5f60003",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        },
        {
          "id": "66d05001a1b2c3d4e5f60016",
          "txt": "The heavy stone gates part! Enter the depths and claim your prize.",
          "characterId": "66d02001a1b2c3d4e5f60003",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a1"
        }
      ],
      "choices": [],
      "createdAt": 1760211754129,
      "updatedAt": 1762196990901,
      "deletedAt": null
    },
    {
      "_id": "66d04001a1b2c3d4e5f60010",
      "name": "Guardian - Turned Back",
      "autoChoice": false,
      "storyId": "66d00001a1b2c3d4e5f60001",
      "sceneId": "66d01001a1b2c3d4e5f60003",
      "coords": {
        "x": 1440,
        "y": 350
      },
      "size": {
        "width": 220,
        "height": 160
      },
      "lines": [
        {
          "id": "66d05001a1b2c3d4e5f60017",
          "txt": "Return when you are prepared. The seal remains unbroken.",
          "characterId": "66d02001a1b2c3d4e5f60003",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        }
      ],
      "choices": [],
      "createdAt": 1760211754130,
      "updatedAt": 1762196990902,
      "deletedAt": null
    },
    {
      "_id": "66d04001a1b2c3d4e5f60011",
      "name": "Kael - Name Revealed",
      "autoChoice": false,
      "storyId": "66d00001a1b2c3d4e5f60001",
      "sceneId": "66d01001a1b2c3d4e5f60001",
      "coords": {
        "x": 360,
        "y": 450
      },
      "size": {
        "width": 220,
        "height": 160
      },
      "lines": [
        {
          "id": "66d05001a1b2c3d4e5f60019",
          "txt": "Dawnseeker... an auspicious name in a twilight realm. Stand tall, {{Player Name}}.",
          "characterId": "66d02001a1b2c3d4e5f60001",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        }
      ],
      "choices": [
        {
          "id": "66d06001a1b2c3d4e5f60015",
          "txt": "Thank you, Kael. Farewell.",
          "nextBeatId": "",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        }
      ],
      "createdAt": 1760211754131,
      "updatedAt": 1762196990903,
      "deletedAt": null
    },
    {
      "_id": "66d04001a1b2c3d4e5f60012",
      "name": "Guardian - Seal Assessment",
      "autoChoice": true,
      "storyId": "66d00001a1b2c3d4e5f60001",
      "sceneId": "66d01001a1b2c3d4e5f60003",
      "coords": {
        "x": 1440,
        "y": -150
      },
      "size": {
        "width": 220,
        "height": 160
      },
      "lines": [
        {
          "id": "66d05001a1b2c3d4e5f60024",
          "txt": "*The spectral barrier ripples with ancient power as invisible eyes peer into your soul...*",
          "characterId": "66d02001a1b2c3d4e5f60003",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        }
      ],
      "choices": [
        {
          "id": "66d06001a1b2c3d4e5f60017",
          "txt": "(Seal Dissolves)",
          "nextBeatId": "66d04001a1b2c3d4e5f60008",
          "logic": "||",
          "conditions": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60003",
              "operator": "==",
              "value": true
            },
            {
              "storyVarId": "66d03001a1b2c3d4e5f60004",
              "operator": "==",
              "value": true
            }
          ],
          "results": [],
          "order": "a0"
        },
        {
          "id": "66d06001a1b2c3d4e5f60018",
          "txt": "(Wards Repel)",
          "nextBeatId": "66d04001a1b2c3d4e5f60010",
          "logic": "&&",
          "conditions": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60003",
              "operator": "==",
              "value": false
            },
            {
              "storyVarId": "66d03001a1b2c3d4e5f60004",
              "operator": "==",
              "value": false
            }
          ],
          "results": [],
          "order": "a1"
        }
      ],
      "createdAt": 1760211754132,
      "updatedAt": 1762196990904,
      "deletedAt": null
    },
    {
      "_id": "66d04001a1b2c3d4e5f60013",
      "name": "Guardian - Ascended Light Victory",
      "autoChoice": false,
      "storyId": "66d00001a1b2c3d4e5f60001",
      "sceneId": "66d01001a1b2c3d4e5f60003",
      "coords": {
        "x": 1700,
        "y": -150
      },
      "size": {
        "width": 220,
        "height": 160
      },
      "lines": [
        {
          "id": "66d05001a1b2c3d4e5f60025",
          "txt": "The guardian spirit bows with ancient reverence. 'A soul purified by selfless compassion needs no steel or sorcery.'",
          "characterId": "66d02001a1b2c3d4e5f60003",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        },
        {
          "id": "66d05001a1b2c3d4e5f60026",
          "txt": "The heavy stone gates dissolve into shimmering aurora light. You have unlocked the peaceful Catacombs Sanctuary!",
          "characterId": "66d02001a1b2c3d4e5f60003",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a1"
        }
      ],
      "choices": [],
      "createdAt": 1760211754133,
      "updatedAt": 1762196990905,
      "deletedAt": null
    },
    {
      "_id": "66d04001a1b2c3d4e5f60014",
      "name": "Guardian - Gate Runes Inspection",
      "autoChoice": false,
      "storyId": "66d00001a1b2c3d4e5f60001",
      "sceneId": "66d01001a1b2c3d4e5f60003",
      "coords": {
        "x": 360,
        "y": 250
      },
      "size": {
        "width": 220,
        "height": 160
      },
      "lines": [],
      "choices": [
        {
          "id": "66d06001a1b2c3d4e5f60019",
          "txt": "[Channel Steel] Test your tempered blade against the runic barrier.",
          "nextBeatId": "66d04001a1b2c3d4e5f60012",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        },
        {
          "id": "66d06001a1b2c3d4e5f60020",
          "txt": "[Channel Spirit] Petition the ancient spirits to weigh your soul.",
          "nextBeatId": "66d04001a1b2c3d4e5f60015",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a1"
        },
        {
          "id": "66d06001a1b2c3d4e5f60021",
          "txt": "[Step back from the archway]",
          "nextBeatId": "",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a2"
        }
      ],
      "createdAt": 1760211754134,
      "updatedAt": 1762196990906,
      "deletedAt": null
    },
    {
      "_id": "66d04001a1b2c3d4e5f60015",
      "name": "Guardian - Trial Judgment",
      "autoChoice": true,
      "storyId": "66d00001a1b2c3d4e5f60001",
      "sceneId": "66d01001a1b2c3d4e5f60003",
      "coords": {
        "x": 1440,
        "y": -300
      },
      "size": {
        "width": 220,
        "height": 160
      },
      "lines": [
        {
          "id": "66d05001a1b2c3d4e5f60029",
          "txt": "*The gate shimmers, weighing the compassion within your spirit...*",
          "characterId": "66d02001a1b2c3d4e5f60003",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        }
      ],
      "choices": [
        {
          "id": "66d06001a1b2c3d4e5f60023",
          "txt": "(Spirit Worthy)",
          "nextBeatId": "66d04001a1b2c3d4e5f60016",
          "logic": "&&",
          "conditions": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60005",
              "operator": ">=",
              "value": 2
            }
          ],
          "results": [],
          "order": "a0"
        },
        {
          "id": "66d06001a1b2c3d4e5f60024",
          "txt": "(Spirit Unproven)",
          "nextBeatId": "66d04001a1b2c3d4e5f60010",
          "logic": "&&",
          "conditions": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60005",
              "operator": "<",
              "value": 2
            }
          ],
          "results": [],
          "order": "a1"
        }
      ],
      "createdAt": 1760211754135,
      "updatedAt": 1762196990907,
      "deletedAt": null
    },
    {
      "_id": "66d04001a1b2c3d4e5f60016",
      "name": "Guardian - Trial Ascendance",
      "autoChoice": true,
      "storyId": "66d00001a1b2c3d4e5f60001",
      "sceneId": "66d01001a1b2c3d4e5f60003",
      "coords": {
        "x": 1680,
        "y": -300
      },
      "size": {
        "width": 220,
        "height": 160
      },
      "lines": [
        {
          "id": "66d05001a1b2c3d4e5f60030",
          "txt": "*A luminous beam bathes the archway as your artifacts resonate with the gate...*",
          "characterId": "66d02001a1b2c3d4e5f60003",
          "logic": "&&",
          "conditions": [],
          "results": [],
          "order": "a0"
        }
      ],
      "choices": [
        {
          "id": "66d06001a1b2c3d4e5f60025",
          "txt": "(Ascended Light)",
          "nextBeatId": "66d04001a1b2c3d4e5f60013",
          "logic": "&&",
          "conditions": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60003",
              "operator": "==",
              "value": true
            }
          ],
          "results": [],
          "order": "a0"
        },
        {
          "id": "66d06001a1b2c3d4e5f60026",
          "txt": "(Sanctified Resolve)",
          "nextBeatId": "66d04001a1b2c3d4e5f60008",
          "logic": "&&",
          "conditions": [
            {
              "storyVarId": "66d03001a1b2c3d4e5f60003",
              "operator": "==",
              "value": false
            }
          ],
          "results": [],
          "order": "a1"
        }
      ],
      "createdAt": 1760211754136,
      "updatedAt": 1762196990908,
      "deletedAt": null
    }
  ]
}
