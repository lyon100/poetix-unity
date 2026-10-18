{
  "formatVersion": 1,
  "story": {
    "title": "Ruben's Dagger",
    "logline": "A penniless gladiator has minutes before he's dragged into the arena - just enough time to find coin, gather courage, or make peace with a dying man, before facing an opponent built to kill him.",
    "synopsis": "Ruben waits in a damp holding room beneath the arena, the crowd's roar bleeding through the stone above him. He has only a rusty dagger and a private, unspoken reason for being here - something about a promise, and someone watching from the royal box. Nearby, Ezekiel, another fighter, has already given up; he sits tracing old scars, certain the fight is already lost. Behind a barred window in the far wall, a merchant does business with anyone about to risk their life.\n\nBefore the guard comes to take him up, Ruben can spend his remaining time three ways: talk to Ezekiel, who may hand over his coin purse rather than see it go to waste - a decision he can meet with cruelty, encouragement, or quiet acceptance; visit the merchant to trade what coin he has for a mace, a shield, or bottled courage, haggling with his own dagger and boots if he comes up short; or skip both and head straight for the stairs. Whichever path he takes, the guard eventually arrives to lead him up - silently, or with one small, human exchange along the way - before shoving him out into the sunlight to face an opponent built like a mountain.",
    "elevatorPitch": "Ruben has nothing but a rusty dagger and a debt he can't explain - not even to himself. In the minutes before he's forced into the arena, he can barter with a shadowy merchant for real weapons, try to talk a broken man out of giving up, or walk straight up the stairs to meet an opponent twice his size. Every choice he makes below ground follows him up into the light.",
    "thumbnail": "https://res.cloudinary.com/dbdrnjhpm/image/upload/v1787848185/thumbnails/image_00562__zpdmme.png",
    "drawer": false,
    "enableVoiceover": false,
    "enableCharacters": false,
    "enableI18n": false,
    "characters": [
      {
        "name": "Narrator",
        "description": "",
        "img": "https://res.cloudinary.com/dbdrnjhpm/image/upload/v1774455766/characters/image_00291__dj4dxa.png",
        "id": "09aac4ca-7e94-4dff-90a8-26a31987a4a0"
      },
      {
        "name": "Ruben",
        "description": "A penniless fighter with nothing to his name but a rusty dagger, minutes from being pushed into the arena. He isn't fighting for glory or money - something, or someone, waiting in the crowd is the only reason he's here at all.",
        "img": "https://res.cloudinary.com/dbdrnjhpm/image/upload/v1774469910/characters/image_00245__j6u0pd.png",
        "id": "043aad59-f807-4f45-809b-f7aa3d4176ed"
      },
      {
        "name": "Guard",
        "description": "The one escorting fighters up to the arena floor. Gruff, unreadable, and unwilling to give his name - but he'll drop a warning if he likes you.",
        "img": "https://res.cloudinary.com/dbdrnjhpm/image/upload/v1774469908/characters/image_00240__sv039q.png",
        "id": "8b11c089-95f1-4b09-9527-b8c2f7c11378"
      },
      {
        "name": "Ezekiel",
        "description": "Another fighter waiting his turn, slumped on a cracked bench and tracing old scars on his arm. He's already made peace with losing, and whatever coin he's carrying, he doesn't seem to think he'll need it much longer.",
        "img": "https://res.cloudinary.com/dbdrnjhpm/image/upload/v1774469746/characters/image_00224__cn6yul.png",
        "id": "e4e2df88-76f6-44ee-9cea-3a5a220ed879"
      },
      {
        "name": "Merchant",
        "description": "A sly figure working a stall wedged behind iron bars, dealing in mace, shield, and bottled courage to fighters with nothing left to lose. Friendly enough, as long as you're buying.",
        "img": "https://res.cloudinary.com/dbdrnjhpm/image/upload/v1774469752/characters/image_00218__vy0v3c.png",
        "id": "a8b021a3-c859-40af-97d6-a6cb8cd767e5"
      }
    ],
    "blackboard": [
      {
        "name": "coins",
        "type": "number",
        "value": 0,
        "id": "66de56a5-18ba-4a86-b419-c5ca78d80d48"
      },
      {
        "name": "motivate_ezekiel",
        "type": "boolean",
        "value": false,
        "id": "0885eab9-4419-462c-8b1f-6ed7170ae140"
      },
      {
        "name": "wait_for_guard",
        "type": "boolean",
        "value": false,
        "id": "4d9e79e2-c1cf-40c1-a2a0-94337ae43988"
      },
      {
        "name": "merchant_met",
        "type": "boolean",
        "value": false,
        "id": "6f787f73-62cf-4122-b043-fcc1f0ec7cf7"
      },
      {
        "name": "guard_angry",
        "type": "boolean",
        "value": false,
        "id": "2723afc3-fea7-467e-97c7-29d14dd7b1e9"
      },
      {
        "name": "have_mace",
        "type": "boolean",
        "value": false,
        "id": "31e2850d-f7cd-4e51-85cb-49f3e97b2d5c"
      },
      {
        "name": "bottles",
        "type": "number",
        "value": 0,
        "id": "e0128849-2aaa-4785-a610-0ecb02667394"
      },
      {
        "name": "have_shield",
        "type": "boolean",
        "value": false,
        "id": "0e3adae4-c7bf-4fa0-b88b-0a2baf4af5c7"
      },
      {
        "name": "ezekiel_met",
        "type": "boolean",
        "value": false,
        "id": "627addf3-f4b8-4d5e-90b2-50e839d0e3db"
      }
    ],
    "scenes": [
      {
        "name": "Exposition",
        "id": "51c0ab79-dbb9-4b95-bf25-9a1e88e8542b"
      },
      {
        "name": "Ezekiel",
        "id": "4fed6dd4-f53c-42a3-b18c-64ffe8a40426"
      },
      {
        "name": "Merchant",
        "id": "507c0fb0-cf53-482f-888f-6079b5a5bfb5"
      },
      {
        "name": "Going Up",
        "id": "82b53e85-a706-410a-8e58-3ddbc537dd0e"
      }
    ]
  },
  "beats": [
    {
      "_id": "6a717d8f6296f23c88c81478",
      "name": "Exposition",
      "autoChoice": true,
      "sceneId": "51c0ab79-dbb9-4b95-bf25-9a1e88e8542b",
      "coords": {
        "x": 7.00006103515625,
        "y": 183
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "b43a855f-15c0-4543-963a-51eeab24c4dd",
          "order": "a2",
          "txt": "His heart pounds - not for glory nor wealth, but for the hope of saving someone's life.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "cb20745e-c2e3-46a6-a0be-a5a75a6d8575",
          "order": "a1",
          "txt": "Ruben stands at a damp room below the arena, the distant cheers of the crowd echoing through the stone corridors, they are waiting for him.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "3097dfa5-cc16-42c1-b21e-0150db0590fb",
          "order": "a3",
          "txt": "The guard blocking the stairway leading up looks at him.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "028df78c-8d73-40cb-81ad-d44f7989185e",
          "order": "a4",
          "txt": "We must go, get ready.",
          "characterId": "8b11c089-95f1-4b09-9527-b8c2f7c11378",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "352911ff-9d3b-450a-93af-241376efc73a",
          "order": "a5",
          "txt": "Ruben touches the rusty dagger at his belt - his only possession.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "e6c215a2-2813-48ac-883d-f3dab880ab19",
          "order": "a6",
          "txt": "Across the chamber, Ezikiel sits alone, tracing scars on his forearm.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "9675ba8e-6ac8-4830-8693-b31a36a3f3e5",
          "order": "a7",
          "txt": "In a shadowy arch at the far wall, behind a few iron bars, sits the merchant’s stall - a place for last-minute bargains and risky trades.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "61c33d96-239e-42f2-9934-530a56ba4fc8",
          "order": "a1",
          "txt": "",
          "nextBeatId": "6a7193cb6296f23c88c81a33",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a7193cb6296f23c88c81a33",
      "name": "Crossroads",
      "autoChoice": false,
      "sceneId": "51c0ab79-dbb9-4b95-bf25-9a1e88e8542b",
      "coords": {
        "x": 174.99993896484375,
        "y": 180.3333740234375
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [],
      "choices": [
        {
          "id": "163ffc46-a624-4030-8b72-e039d52844bc",
          "order": "a0",
          "txt": "Approach the merchant window",
          "nextBeatId": "6a71d53e6296f23c88c82ba4",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "9f946263-8d2e-480c-91f1-5e36375e3e7b",
          "order": "a1",
          "txt": "Approach Ezekiel",
          "nextBeatId": "6a71e6536296f23c88c840e5",
          "results": [],
          "conditions": [
            {
              "storyVarId": "627addf3-f4b8-4d5e-90b2-50e839d0e3db",
              "operator": "==",
              "value": false
            }
          ],
          "logic": "&&"
        },
        {
          "id": "4532fb5d-ef68-43d9-9900-b31ce3a6220d",
          "order": "a2",
          "txt": "Go fight",
          "nextBeatId": "6a7210f96296f23c88c8520f",
          "results": [],
          "conditions": [
            {
              "storyVarId": "627addf3-f4b8-4d5e-90b2-50e839d0e3db",
              "operator": "==",
              "value": true
            },
            {
              "storyVarId": "6f787f73-62cf-4122-b043-fcc1f0ec7cf7",
              "operator": "==",
              "value": true
            }
          ],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71e6536296f23c88c840e5",
      "name": "Ezekiel",
      "autoChoice": false,
      "sceneId": "4fed6dd4-f53c-42a3-b18c-64ffe8a40426",
      "coords": {
        "x": 120.66668701171875,
        "y": 155
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "af0dc242-30e7-4ce1-838f-89a354da3126",
          "order": "a0",
          "txt": "Ezikiel sits on a cracked bench, his posture defeated, face shadowed.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [
            {
              "storyVarId": "627addf3-f4b8-4d5e-90b2-50e839d0e3db",
              "action": "set",
              "value": true
            }
          ],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "7fdb6cf1-3f24-41ce-8805-3d5f833e8290",
          "order": "a1",
          "txt": "Are you ready?",
          "characterId": "043aad59-f807-4f45-809b-f7aa3d4176ed",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "86db6b0d-6a89-4aa7-bc8d-cd151f7d05bc",
          "order": "a2",
          "txt": "Ezekiel keeps looking down.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "0dcb0d58-f121-4dac-9541-5026b8173dcb",
          "order": "a3",
          "txt": "I'm ready, I hope the next life will be better for me.",
          "characterId": "e4e2df88-76f6-44ee-9cea-3a5a220ed879",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "20185eb5-2b44-419a-9bd3-892743c6fbd5",
          "order": "a0",
          "txt": "I meant ready to fight!",
          "nextBeatId": "6a71e6f86296f23c88c843de",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "61f237c4-fbbc-4dbd-ae28-925facbe1d30",
          "order": "a1",
          "txt": "Get yourself together man!",
          "nextBeatId": "6a71e6f86296f23c88c843de",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "924b67b6-db3b-4528-adc9-d86185793c94",
          "order": "a2",
          "txt": "I wish you luck.",
          "nextBeatId": "6a71e6a76296f23c88c842b3",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71e6a76296f23c88c842b3",
      "name": "Ezekiel Not Motivated",
      "autoChoice": true,
      "sceneId": "4fed6dd4-f53c-42a3-b18c-64ffe8a40426",
      "coords": {
        "x": 256.6666564941406,
        "y": 103.66668701171875
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "e214d41a-2dcf-40b2-8069-51d508ddbe2b",
          "order": "a0",
          "txt": "Ezekiel does not move",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "eb7614ef-acc1-4a77-9e28-3c2ae1605ca3",
          "order": "a0",
          "txt": "",
          "nextBeatId": "6a7193cb6296f23c88c81a33",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71e6f86296f23c88c843de",
      "name": "Ezekiel Gives Coins",
      "autoChoice": false,
      "sceneId": "4fed6dd4-f53c-42a3-b18c-64ffe8a40426",
      "coords": {
        "x": 268.0000305175781,
        "y": 233.66668701171875
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "76d8e966-8922-4e03-826e-842e82c785c8",
          "order": "a0",
          "txt": "Hope’s just another bet.",
          "characterId": "e4e2df88-76f6-44ee-9cea-3a5a220ed879",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "b3c1df32-0c85-42d2-91e4-470c42e6b622",
          "order": "a1",
          "txt": "He looks up - straight into Ruben's eyes and presses a pouch of coins into Ruben’s hand.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "021123bb-4fc1-4ce1-a86c-d6521a9e0e66",
          "order": "a2",
          "txt": "Take these.",
          "characterId": "e4e2df88-76f6-44ee-9cea-3a5a220ed879",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "6cef7d05-080a-4b0b-af15-113bb1e1e879",
          "order": "a0",
          "txt": "Why? What about you?",
          "nextBeatId": "6a71e7406296f23c88c844bf",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "3c8495cb-8b11-43a5-b02d-f1982e6fb2e9",
          "order": "a1",
          "txt": "[Take the pouch]",
          "nextBeatId": "6a71e7586296f23c88c84524",
          "results": [
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "action": "set",
              "value": 10
            }
          ],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71e7406296f23c88c844bf",
      "name": "Hesitate Taking coins",
      "autoChoice": false,
      "sceneId": "4fed6dd4-f53c-42a3-b18c-64ffe8a40426",
      "coords": {
        "x": 404.0000305175781,
        "y": 313.6666564941406
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "a6015ae7-f454-4cbf-866f-a277eb71373b",
          "order": "a0",
          "txt": "It's over for me, you can still fix what you did and get a second chance in this life.",
          "characterId": "e4e2df88-76f6-44ee-9cea-3a5a220ed879",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "9a12cec7-589d-4e1d-9618-2939f6e2400b",
          "order": "a0",
          "txt": "I won't take it",
          "nextBeatId": "6a71e7586296f23c88c84524",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "3833255c-b96d-440d-a95e-feda99406c3c",
          "order": "a1",
          "txt": "[Take the pouch]",
          "nextBeatId": "6a71e7586296f23c88c84524",
          "results": [
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "action": "set",
              "value": 10
            }
          ],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71e7586296f23c88c84524",
      "name": "Pouch Conclusion",
      "autoChoice": true,
      "sceneId": "4fed6dd4-f53c-42a3-b18c-64ffe8a40426",
      "coords": {
        "x": 618.0000305175781,
        "y": 227.66665649414062
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "05230d72-9dba-4c04-ae96-d41effc97b38",
          "order": "a0",
          "txt": "Ezekiel puts the pouch back in his pocket and goes back to his defeated posture.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "operator": "==",
              "value": 0
            }
          ],
          "logic": "&&"
        },
        {
          "id": "69ece2f3-b817-43ca-8466-3d56897c9a56",
          "order": "a1",
          "txt": "I hope you beat the hell out of them.",
          "characterId": "e4e2df88-76f6-44ee-9cea-3a5a220ed879",
          "results": [],
          "conditions": [
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "operator": ">",
              "value": 0
            }
          ],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "4a9027c2-5786-42d9-9ae6-9d4ce987bd19",
          "order": "a0",
          "txt": "",
          "nextBeatId": "6a7193cb6296f23c88c81a33",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71d0916296f23c88c82341",
      "name": "Merchant First Meeting",
      "autoChoice": false,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 132,
        "y": 228.33331298828125
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "4076fb3d-a288-4638-bc81-40a55d3e8f4d",
          "order": "a0",
          "txt": "A small square-shaped cut in the stone wall blocked by thick iron bars - behind them a table in a dark room. No one seems to be there.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [
            {
              "storyVarId": "6f787f73-62cf-4122-b043-fcc1f0ec7cf7",
              "action": "set",
              "value": true
            }
          ],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "d0cbcf5f-9863-4b8f-aeac-c9819f31c399",
          "order": "a0",
          "txt": "[Inspect the items on the table]",
          "nextBeatId": "6a71d1716296f23c88c82587",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "76c4a0e8-1c79-4d33-a8e3-3da03cc3717d",
          "order": "a3",
          "txt": "[Wait]",
          "nextBeatId": "6a71d1216296f23c88c82479",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "255fded8-1a5b-43bc-b030-3c3693acbc0b",
          "order": "a2",
          "txt": "[Call out]",
          "nextBeatId": "6a71d15b6296f23c88c82558",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71d1216296f23c88c82479",
      "name": "Wait",
      "autoChoice": false,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 241.333251953125,
        "y": 397
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "9aef53d8-378e-4786-97d1-72b98bd4e5b1",
          "order": "a0",
          "txt": "Ruben stands still for a few moments",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "8cfad0f5-c17a-42ad-b24a-770a55ad5b41",
          "order": "a1",
          "txt": "What are you doing? We got to go.",
          "characterId": "8b11c089-95f1-4b09-9527-b8c2f7c11378",
          "results": [],
          "conditions": [
            {
              "storyVarId": "2723afc3-fea7-467e-97c7-29d14dd7b1e9",
              "operator": "==",
              "value": false
            }
          ],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "823ad7e8-defa-4edb-8a6e-b2a57c408867",
          "order": "a0",
          "txt": "[Call out]",
          "nextBeatId": "6a71d15b6296f23c88c82558",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "f321e49c-f90d-421e-906d-a44a92968ea2",
          "order": "a1",
          "txt": "[Inspect the items on the table]",
          "nextBeatId": "6a71d4ef6296f23c88c82b09",
          "results": [
            {
              "storyVarId": "2723afc3-fea7-467e-97c7-29d14dd7b1e9",
              "action": "set",
              "value": ""
            }
          ],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71d15b6296f23c88c82558",
      "name": "Call Out",
      "autoChoice": true,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 566.2999359130858,
        "y": 228.76671905517583
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "ac239201-402c-4d0f-baba-3147d0904e45",
          "order": "a0",
          "txt": "Is someone here?",
          "characterId": "043aad59-f807-4f45-809b-f7aa3d4176ed",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "35317eac-4a1c-466c-aca2-91bc3843e91f",
          "order": "a1",
          "txt": "Ruben squints, straining to see anything deeper in the room, but the darkness swallows every detail.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "47a2cffc-2bff-4960-8188-f29d1aa4d729",
          "order": "a2",
          "txt": "Aye I'm coming!",
          "characterId": "a8b021a3-c859-40af-97d6-a6cb8cd767e5",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "d8619620-ee2a-4c67-b09c-9bc2fcabc2ca",
          "order": "a0",
          "txt": "",
          "nextBeatId": "6a71d21c6296f23c88c826f3",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71d1716296f23c88c82587",
      "name": "Inspect Items",
      "autoChoice": false,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 245.99993896484375,
        "y": 84.99996948242188
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "9ce43c7e-df00-46cd-bdea-ff7acd5e9d4a",
          "order": "a0",
          "txt": "Dim light creeps into the room, illuminating a scarred wooden table cluttered with a mace (still serviceable), a dented little shield, and a trio of dusty bottles.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "918ef98e-a606-4764-a6ae-756ca3637370",
          "order": "a1",
          "txt": "What are you doing? We got to go.",
          "characterId": "8b11c089-95f1-4b09-9527-b8c2f7c11378",
          "results": [],
          "conditions": [
            {
              "storyVarId": "2723afc3-fea7-467e-97c7-29d14dd7b1e9",
              "operator": "==",
              "value": false
            }
          ],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "c113145d-e72d-4022-8f6a-f396b55f08e4",
          "order": "a0",
          "txt": "[Call out]",
          "nextBeatId": "6a71d15b6296f23c88c82558",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "c56cc390-16e1-4c9e-9575-9391e9224272",
          "order": "a1",
          "txt": "[Wait]",
          "nextBeatId": "6a71d4ef6296f23c88c82b09",
          "results": [
            {
              "storyVarId": "2723afc3-fea7-467e-97c7-29d14dd7b1e9",
              "action": "set",
              "value": true
            }
          ],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71d21c6296f23c88c826f3",
      "name": "Merchant Appears",
      "autoChoice": true,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 520.7001312255859,
        "y": 362.6331726074219
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "61da7d9f-4157-421d-98ef-60d9b29287c9",
          "order": "a0",
          "txt": "The merchant's sharp eyes flick from your pouch to the battered dagger at your hip. He gives a sly grin.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "operator": ">",
              "value": 0
            }
          ],
          "logic": "&&"
        },
        {
          "id": "667bb2a4-9527-4b14-bcf5-a7f18d76c964",
          "order": "a1",
          "txt": "The merchant's sharp eyes rest on the battered dagger at your hip. He gives a sly grin. ",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "operator": "==",
              "value": 0
            }
          ],
          "logic": "&&"
        },
        {
          "id": "3833d4d3-c3f9-43f7-ba9b-727fcec23ddf",
          "order": "a2",
          "txt": "Looking to last the night, eh? Won't be an easy task with this old thing.",
          "characterId": "a8b021a3-c859-40af-97d6-a6cb8cd767e5",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "ed2af9c8-f1da-4f87-a5ba-7ad0a31b7129",
          "order": "a3",
          "txt": "Do you have coin?",
          "characterId": "a8b021a3-c859-40af-97d6-a6cb8cd767e5",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "c9c3c177-c4a3-4f80-8301-65d338cb88c5",
          "order": "Zz",
          "txt": "A shadowy figure of a young man appears out of the darkness. ",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "f3814102-71ba-4623-8b2e-7aa42ec24847",
          "order": "a0",
          "txt": "",
          "nextBeatId": "6a71d7556296f23c88c82f65",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71d4ef6296f23c88c82b09",
      "name": "Wait too long",
      "autoChoice": true,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 364.2333099365234,
        "y": 236.00006103515625
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "8b898774-5f32-4a1b-b93a-71c31943fcb4",
          "order": "a0",
          "txt": "I hear you.",
          "characterId": "a8b021a3-c859-40af-97d6-a6cb8cd767e5",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "49902f24-ac29-4327-9370-b7ef3d5c44d1",
          "order": "a0",
          "txt": "",
          "nextBeatId": "6a71d21c6296f23c88c826f3",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71d53e6296f23c88c82ba4",
      "name": "Approach Merchant",
      "autoChoice": true,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 137.9725116895592,
        "y": 545.3694972826088
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [],
      "choices": [
        {
          "id": "30cf1124-1868-4d0c-93f7-6fdb46fc721a",
          "order": "a0",
          "txt": "",
          "nextBeatId": "6a71d0916296f23c88c82341",
          "results": [],
          "conditions": [
            {
              "storyVarId": "6f787f73-62cf-4122-b043-fcc1f0ec7cf7",
              "operator": "==",
              "value": false
            }
          ],
          "logic": "&&"
        },
        {
          "id": "439f2402-cab7-4073-8d6a-39033f87b94a",
          "order": "a1",
          "txt": "",
          "nextBeatId": "6a71d7556296f23c88c82f65",
          "results": [],
          "conditions": [
            {
              "storyVarId": "6f787f73-62cf-4122-b043-fcc1f0ec7cf7",
              "operator": "==",
              "value": true
            }
          ],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71d6946296f23c88c82e29",
      "name": "No Coins",
      "autoChoice": true,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 829.9148453090506,
        "y": 401.4939912082839
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "c690dd3b-ecc2-4faf-ac18-258380ba090b",
          "order": "a0",
          "txt": "He lets out a short, humorless laugh.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "f5426857-1e78-48a9-80f6-2327995fc075",
          "order": "a1",
          "txt": "No coin, no goods. this is no charity. Move along, little lamb.",
          "characterId": "a8b021a3-c859-40af-97d6-a6cb8cd767e5",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "704cca55-0994-46ee-9e16-a951aa3f7afa",
          "order": "a0",
          "txt": "",
          "nextBeatId": "6a7193cb6296f23c88c81a33",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71d6ee6296f23c88c82ebe",
      "name": "Consider Items",
      "autoChoice": false,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 695.2750570678712,
        "y": 729.9114947509767
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [],
      "choices": [
        {
          "id": "2f105fa2-44ee-4b06-9a6b-6fa798fe2b7e",
          "order": "a0",
          "txt": "Ask about the mace",
          "nextBeatId": "6a71db096296f23c88c83181",
          "results": [],
          "conditions": [
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "operator": ">",
              "value": 0
            },
            {
              "storyVarId": "31e2850d-f7cd-4e51-85cb-49f3e97b2d5c",
              "operator": "==",
              "value": false
            }
          ],
          "logic": "&&"
        },
        {
          "id": "1185580a-25c6-4c16-95e0-dc84aca9f12a",
          "order": "a1",
          "txt": "Ask about the small shield",
          "nextBeatId": "6a71db096296f23c88c83183",
          "results": [],
          "conditions": [
            {
              "storyVarId": "0e3adae4-c7bf-4fa0-b88b-0a2baf4af5c7",
              "operator": "==",
              "value": false
            }
          ],
          "logic": "&&"
        },
        {
          "id": "2660ffb9-ebc7-4ade-b8e8-367098370817",
          "order": "a2",
          "txt": "Ask about the bottles",
          "nextBeatId": "6a71db096296f23c88c83185",
          "results": [],
          "conditions": [
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "operator": ">",
              "value": 0
            }
          ],
          "logic": "&&"
        },
        {
          "id": "5b979cde-f514-44b4-a872-0d98403c54be",
          "order": "a3",
          "txt": "Actually, let me have a think about it",
          "nextBeatId": "6a7193cb6296f23c88c81a33",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71d7556296f23c88c82f65",
      "name": "Merchant",
      "autoChoice": false,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 681.6482162807298,
        "y": 404.5606110813307
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "2a859ce1-f5b3-4478-90ee-59f9bb7f2011",
          "order": "a0",
          "txt": "Coin?",
          "characterId": "a8b021a3-c859-40af-97d6-a6cb8cd767e5",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "3aef2eb7-f2a7-47b0-8f3a-6c2b3de8d126",
          "order": "a0",
          "txt": "No",
          "nextBeatId": "6a71d6946296f23c88c82e29",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "0a3de12a-f8b3-474f-81e9-0be04fdedf8e",
          "order": "a1",
          "txt": "Check pouch",
          "nextBeatId": "6a71db9c6296f23c88c83236",
          "results": [],
          "conditions": [
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "operator": ">",
              "value": 0
            }
          ],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71db096296f23c88c83181",
      "name": "Ask About Mace",
      "autoChoice": false,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 604.0384280395507,
        "y": 1002.6332000732423
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "26f1c21c-7aee-4bd3-aa19-0040dd92b11f",
          "order": "a0",
          "txt": "The merchant's eyes gleam as you point to the battered mace.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "fd6c56be-e26c-4769-a521-8d90e0999026",
          "order": "a1",
          "txt": "Good choice! This weapon may look worn, but it's as strong and steady as can be.",
          "characterId": "a8b021a3-c859-40af-97d6-a6cb8cd767e5",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "d3f93407-5b9d-498d-ab05-616bbe4012a9",
          "order": "a2",
          "txt": "It will cost you a dozen.",
          "characterId": "",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "f79df841-9867-48b4-a791-a415a85a7f60",
          "order": "a0",
          "txt": "Let me think",
          "nextBeatId": "6a71d6ee6296f23c88c82ebe",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "228765a8-bff3-4d33-ab66-37b98bf1016b",
          "order": "a1",
          "txt": "I don't have enough coins",
          "nextBeatId": "6a71e0f06296f23c88c83992",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71db096296f23c88c83183",
      "name": "Ask About Small Shield",
      "autoChoice": false,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 967.6234385681155,
        "y": 555.1915222167968
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "d4bc761d-c02a-4dac-b0fa-aa4e0a2ed3f2",
          "order": "a0",
          "txt": "The merchant lifts the small shield with a flick of his wrist.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "41451a4f-27b5-43d2-bcc8-22b0758729f7",
          "order": "a1",
          "txt": "Light enough to carry for hours, but tough as an ox’s hide. It might just be the difference between a bruise and a broken bone.",
          "characterId": "a8b021a3-c859-40af-97d6-a6cb8cd767e5",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "0dfae004-f375-4622-a03d-af702b58db18",
          "order": "a2",
          "txt": "It'll cost you six.",
          "characterId": "a8b021a3-c859-40af-97d6-a6cb8cd767e5",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "04b2e491-b7c7-4d58-b157-b2dacf6ce5c0",
          "order": "a0",
          "txt": "Let me think",
          "nextBeatId": "6a71d6ee6296f23c88c82ebe",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "8773e1d9-21c3-4a00-884b-43b1de86fbf9",
          "order": "a1",
          "txt": "I'll take it",
          "nextBeatId": "6a71e49e6296f23c88c83e13",
          "results": [
            {
              "storyVarId": "0e3adae4-c7bf-4fa0-b88b-0a2baf4af5c7",
              "action": "set",
              "value": true
            },
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "action": "decrement",
              "value": 6
            }
          ],
          "conditions": [
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "operator": ">=",
              "value": 6
            }
          ],
          "logic": "&&"
        },
        {
          "id": "f6d8bcde-c90a-4d28-b8e3-92db6c238313",
          "order": "a2",
          "txt": "I don't have enough coins",
          "nextBeatId": "6a71d6ee6296f23c88c82ebe",
          "results": [],
          "conditions": [
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "operator": "<",
              "value": 6
            }
          ],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71db096296f23c88c83185",
      "name": "Ask About Bottles",
      "autoChoice": false,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 1036.4734442138674,
        "y": 770.8198687744141
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "5e2e01e7-d8b3-4342-b2da-51f7850f9db5",
          "order": "a0",
          "txt": "The merchant grins as you gesture to the collection of mysterious bottles.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "1592a471-f2f2-4e07-a387-4984f4b202be",
          "order": "a1",
          "txt": "Each is a surprise! Some heal, some energize - the one with blue liquid in particular comes from a rare flower that grows in the Kashi mountains.",
          "characterId": "a8b021a3-c859-40af-97d6-a6cb8cd767e5",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "0e177b2d-be97-4371-80ab-c7192ecb6eb7",
          "order": "a2",
          "txt": "Cut this nonsense!",
          "nextBeatId": "6a71de866296f23c88c83674",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "9d2380f6-b638-452a-aa90-0852f59d6278",
          "order": "a1",
          "txt": "Can you elaborate so I can pick something that will suit me?",
          "nextBeatId": "6a71de866296f23c88c83674",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71db9c6296f23c88c83236",
      "name": "Check Pouch",
      "autoChoice": true,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 691.3234350585939,
        "y": 556.0733836364747
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "3aedcb2c-e2fa-48ff-ac94-b35519ba82c1",
          "order": "a0",
          "txt": "Ruben opens his pouch, counting the coins inside. Exactly {{coins}} coins. He then glances at the table, considering which item to inquire about.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "b28e49f8-4afc-4781-930a-a361d78c172d",
          "order": "a0",
          "txt": "",
          "nextBeatId": "6a71d6ee6296f23c88c82ebe",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71de866296f23c88c83674",
      "name": "Vodka!",
      "autoChoice": false,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 1025.006815185547,
        "y": 907.6199969482421
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "fd21f41d-cc72-41cc-ae55-8d8784df385e",
          "order": "a0",
          "txt": "The merchant laughs.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "a292b449-3354-4241-951c-0f89f7d6bc6c",
          "order": "a1",
          "txt": "It's just vodka!",
          "characterId": "a8b021a3-c859-40af-97d6-a6cb8cd767e5",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "11d68253-a326-4d71-ace8-d103519f5a48",
          "order": "a2",
          "txt": "Jokes aside, you never know when having a bottle of decent alcohol might come in handy.",
          "characterId": "a8b021a3-c859-40af-97d6-a6cb8cd767e5",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "ba4ed537-cfec-44c4-a8fb-b035a01fd8ae",
          "order": "a3",
          "txt": "Three coins.",
          "characterId": "a8b021a3-c859-40af-97d6-a6cb8cd767e5",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "31239b64-0ee8-4b93-a5ca-0e7a18734e22",
          "order": "a0",
          "txt": "I'll take three",
          "nextBeatId": "6a71d6ee6296f23c88c82ebe",
          "results": [
            {
              "storyVarId": "e0128849-2aaa-4785-a610-0ecb02667394",
              "action": "increment",
              "value": 3
            },
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "action": "decrement",
              "value": 9
            }
          ],
          "conditions": [
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "operator": ">=",
              "value": 9
            }
          ],
          "logic": "&&"
        },
        {
          "id": "6652c2f2-9dd7-44d4-9a8f-f6cd430090ff",
          "order": "Zz",
          "txt": "I'll take one",
          "nextBeatId": "6a71d6ee6296f23c88c82ebe",
          "results": [
            {
              "storyVarId": "e0128849-2aaa-4785-a610-0ecb02667394",
              "action": "increment",
              "value": 1
            },
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "action": "decrement",
              "value": 3
            }
          ],
          "conditions": [
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "operator": ">=",
              "value": 3
            }
          ],
          "logic": "&&"
        },
        {
          "id": "9d2adc1d-abe8-47d3-8164-5cc66a56af6f",
          "order": "ZzV",
          "txt": "I'll take two",
          "nextBeatId": "6a71d6ee6296f23c88c82ebe",
          "results": [
            {
              "storyVarId": "e0128849-2aaa-4785-a610-0ecb02667394",
              "action": "increment",
              "value": 2
            },
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "action": "decrement",
              "value": 6
            }
          ],
          "conditions": [
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "operator": ">=",
              "value": 6
            }
          ],
          "logic": "&&"
        },
        {
          "id": "3f4fd17e-8730-4a8d-81eb-cd8a95fc3349",
          "order": "a1",
          "txt": "No thank you",
          "nextBeatId": "6a71d6ee6296f23c88c82ebe",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71e0f06296f23c88c83992",
      "name": "How many coins?",
      "autoChoice": true,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 778.1383959960937,
        "y": 1068.0665161132813
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "b4ec9020-b2f1-431d-b680-2fed26022e51",
          "order": "a0",
          "txt": "How much than?",
          "characterId": "a8b021a3-c859-40af-97d6-a6cb8cd767e5",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "ac9ed064-b792-4127-a6ba-d15f55c02946",
          "order": "a1",
          "txt": "I have {{coins}} coins",
          "characterId": "043aad59-f807-4f45-809b-f7aa3d4176ed",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "1c896640-f74d-45fa-9870-bd834ac190c1",
          "order": "a2",
          "txt": "Hahaha get out of here!!",
          "characterId": "a8b021a3-c859-40af-97d6-a6cb8cd767e5",
          "results": [],
          "conditions": [
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "operator": "<",
              "value": 7
            }
          ],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "25d9ea1d-b276-47f2-97b4-2704bd24da7a",
          "order": "a0",
          "txt": "",
          "nextBeatId": "6a71d6ee6296f23c88c82ebe",
          "results": [],
          "conditions": [
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "operator": "<",
              "value": 7
            }
          ],
          "logic": "&&"
        },
        {
          "id": "188252c3-5db0-4e59-9282-29e987efcfc5",
          "order": "a1",
          "txt": "",
          "nextBeatId": "6a71e2416296f23c88c83b09",
          "results": [],
          "conditions": [
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "operator": ">=",
              "value": 7
            }
          ],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71e2416296f23c88c83b09",
      "name": "Making Offer",
      "autoChoice": false,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 976.805021972656,
        "y": 1081.8665100097658
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "09db94b3-5a02-40ed-8a6a-35d5ba2ff326",
          "order": "a0",
          "txt": "The merchant thinks hard about the situation.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "5302d8b6-82eb-4101-9228-c4a28c900475",
          "order": "a1",
          "txt": "Give me all of of it. And your boots and that dagger!",
          "characterId": "",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "a083c84e-5bbb-4c7a-a94f-5710df9a5991",
          "order": "a0",
          "txt": "No deal!",
          "nextBeatId": "6a7193cb6296f23c88c81a33",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "7bacc61a-c16d-4b62-b47c-c54ba131bd20",
          "order": "a1",
          "txt": "hmm... I guess I don't have a choice. here you go.",
          "nextBeatId": "6a7193cb6296f23c88c81a33",
          "results": [
            {
              "storyVarId": "66de56a5-18ba-4a86-b419-c5ca78d80d48",
              "action": "set",
              "value": 0
            },
            {
              "storyVarId": "31e2850d-f7cd-4e51-85cb-49f3e97b2d5c",
              "action": "set",
              "value": true
            }
          ],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "700523e6-5107-4d8b-b2d9-4359c1d94e09",
          "order": "a2",
          "txt": "My coins and my boots. I keep the dagger.",
          "nextBeatId": "6a71e3306296f23c88c83bf8",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "1caa2543-1bd0-42d0-8ed0-f2179a916d9f",
          "order": "a3",
          "txt": "My coins and my dagger. I keep the boots.",
          "nextBeatId": "6a71e3bd6296f23c88c83cc0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71e3306296f23c88c83bf8",
      "name": "Haggle",
      "autoChoice": false,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 928.9383639526363,
        "y": 1230.699887084961
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "965dbd77-bace-4980-b9ef-be6e6235d817",
          "order": "a0",
          "txt": "I want all of your coin and your dagger, you can keep the boots. Deal or no deal?",
          "characterId": "a8b021a3-c859-40af-97d6-a6cb8cd767e5",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "6af5db98-4f45-4b44-8496-46d2abc86225",
          "order": "a0",
          "txt": "No, I need this dagger.",
          "nextBeatId": "6a71d6ee6296f23c88c82ebe",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "4323506f-cb89-4dd6-9ea5-fd93aa0fdbc7",
          "order": "a1",
          "txt": "Agreed",
          "nextBeatId": "6a71e3bd6296f23c88c83cc0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71e3bd6296f23c88c83cc0",
      "name": "Deal",
      "autoChoice": true,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 1091.2717059326167,
        "y": 1277.5332000732421
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "10175e98-c320-48b7-a5bd-50a9af690a96",
          "order": "a0",
          "txt": "Pleasure doing business with you.",
          "characterId": "a8b021a3-c859-40af-97d6-a6cb8cd767e5",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "487e30d0-2e0a-4550-b3fb-573edc824a1c",
          "order": "a1",
          "txt": "He hands you the mace. It feels powerful in your hands, you might have a chance yet.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "e67688cb-4274-4afd-b16e-27076aec4c32",
          "order": "a0",
          "txt": "",
          "nextBeatId": "6a7193cb6296f23c88c81a33",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a71e49e6296f23c88c83e13",
      "name": "Take Shield",
      "autoChoice": true,
      "sceneId": "507c0fb0-cf53-482f-888f-6079b5a5bfb5",
      "coords": {
        "x": 1084.4902720642092,
        "y": 653.6582138061523
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "45055b4e-e8a5-4b6c-a6b5-b33afbcdbba8",
          "order": "a0",
          "txt": "He slides the shield between two bars. ",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "54e00ac8-0631-4323-bbf2-0e3fb29f845a",
          "order": "a1",
          "txt": "This won't hurt you.",
          "characterId": "a8b021a3-c859-40af-97d6-a6cb8cd767e5",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "40c04b74-1bac-4788-b93f-6dab4f464e6a",
          "order": "a0",
          "txt": "",
          "nextBeatId": "6a71d6ee6296f23c88c82ebe",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a720ffb6296f23c88c851a2",
      "name": "Go Fight",
      "autoChoice": false,
      "sceneId": "82b53e85-a706-410a-8e58-3ddbc537dd0e",
      "coords": {
        "x": 710.6666259765625,
        "y": 238.33331298828125
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "0f951d8b-daf6-497a-8755-9bb6d0d2611f",
          "order": "a0",
          "txt": "The guards pushes Ruben into the arena, the harsh sunlight turning the sand beneath his feet to gold. The crowd’s roar becomes a single, pounding heartbeat in his ears.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "28c92c35-ae66-47eb-84ef-0e3ee81b4722",
          "order": "a1",
          "txt": "But just above the chaos, in the splendor of the royal box, Ruben catches sight of her.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "533301b4-0cf1-4a43-be40-ffa56eb36676",
          "order": "a2",
          "txt": "With a deep breath, Ruben steels himself. He lets the noise fall away, moving towards his opponent.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "938725e4-1c52-4744-adec-e7cdfe441eff",
          "order": "a3",
          "txt": "This one's for you.",
          "characterId": "043aad59-f807-4f45-809b-f7aa3d4176ed",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "1f06ff73-855b-48e5-a41c-2f542b4e8b8e",
          "order": "a0V",
          "txt": "Across the ring stands his opponent - A mountain of a man, his armor is old but meticulously maintained, his expression unnervingly calm.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": []
    },
    {
      "_id": "6a7210f96296f23c88c8520f",
      "name": "Following the Guard",
      "autoChoice": false,
      "sceneId": "82b53e85-a706-410a-8e58-3ddbc537dd0e",
      "coords": {
        "x": 234.66668701171875,
        "y": 132
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "443fdac0-834c-4c46-a0b1-96fdf05234d0",
          "order": "a0",
          "txt": "Ruben follows the guard up the narrow, winding stone stairs. Their footsteps echo off the damp walls as the noise of the waiting crowd grows louder above.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "4dd4f488-f0cb-4063-a42e-44dc035f81dd",
          "order": "a0",
          "txt": "Ask the guard for his name.",
          "nextBeatId": "6a7210f96296f23c88c85211",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "7b49888c-3cda-4019-a5b3-4060b45793b5",
          "order": "a1",
          "txt": "Stay silent and keep following.",
          "nextBeatId": "6a7210f96296f23c88c85215",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a7210f96296f23c88c85211",
      "name": "Guard: 'It doesn't matter.'",
      "autoChoice": false,
      "sceneId": "82b53e85-a706-410a-8e58-3ddbc537dd0e",
      "coords": {
        "x": 471.333251953125,
        "y": 68.66668701171875
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "07cd9bf4-09ba-4fea-90c1-04afd319bcb9",
          "order": "a0",
          "txt": "What's your name?",
          "characterId": "043aad59-f807-4f45-809b-f7aa3d4176ed",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "e445146a-1990-4f8c-b524-3162de02f480",
          "order": "a1",
          "txt": "The guard grunts, avoiding Ruben's gaze. \"It doesn't matter,\" he replies, not slowing his pace.",
          "characterId": "8b11c089-95f1-4b09-9527-b8c2f7c11378",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "aa793591-2f1f-4526-8fb2-011ed6b6321b",
          "order": "a0",
          "txt": "Keep following the guard up the stairs.",
          "nextBeatId": "6a7210f96296f23c88c85213",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a7210f96296f23c88c85213",
      "name": "Arena Entrance (with clue)",
      "autoChoice": true,
      "sceneId": "82b53e85-a706-410a-8e58-3ddbc537dd0e",
      "coords": {
        "x": 708.6666870117188,
        "y": 78.66665649414062
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "344cbf7a-7165-4b65-b1cd-a7106f28a927",
          "order": "a0",
          "txt": "At the top of the stairs, the guard pauses to unlock the heavy arena door.",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "77c9d8e4-f834-4488-a420-4cb7e4904f23",
          "order": "a1",
          "txt": "If you want to keep your skin, stay to his right.",
          "characterId": "8b11c089-95f1-4b09-9527-b8c2f7c11378",
          "results": [],
          "conditions": [],
          "logic": "&&"
        },
        {
          "id": "8e9ca6e8-8298-4da0-b9b3-bd6ca15560ef",
          "order": "a2",
          "txt": "What?",
          "characterId": "043aad59-f807-4f45-809b-f7aa3d4176ed",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "ca1023ad-e1c9-4a9a-bc58-686eb3cf9265",
          "order": "a0",
          "txt": "Enter the arena.",
          "nextBeatId": "6a720ffb6296f23c88c851a2",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    },
    {
      "_id": "6a7210f96296f23c88c85215",
      "name": "Arena Entrance (no clue)",
      "autoChoice": true,
      "sceneId": "82b53e85-a706-410a-8e58-3ddbc537dd0e",
      "coords": {
        "x": 462.66668701171875,
        "y": 238
      },
      "size": {
        "width": 100,
        "height": 100
      },
      "lines": [
        {
          "id": "dab84843-0ae8-4b2c-a1ab-f37c3273aab4",
          "order": "a0",
          "txt": "At the top of the stairs, the guard pauses to unlock the heavy arena door. ",
          "characterId": "09aac4ca-7e94-4dff-90a8-26a31987a4a0",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ],
      "choices": [
        {
          "id": "ecc55a28-f033-43c5-b2e0-f01e9fb0f8d6",
          "order": "a0",
          "txt": "Enter the arena.",
          "nextBeatId": "6a720ffb6296f23c88c851a2",
          "results": [],
          "conditions": [],
          "logic": "&&"
        }
      ]
    }
  ]
}
