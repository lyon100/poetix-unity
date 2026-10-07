{
  "title": "Quickstart Dialogue Demo",
  "logline": "A brief conversation demonstrating Poetix branching dialogue, variables, and conditions.",
  "synopsis": "Traveler meets the Village Elder at the crossroads and chooses whether to explore the whispering grove or accept a parting gift.",
  "elevatorPitch": "Experience Poetix branching narrative, typewriter playback, choices, and state mutation in 60 seconds.",
  "thumbnail": "dark_fantasy_background.jpg",
  "characters": [
    {
      "id": "char_elder_001",
      "name": "Village Elder",
      "description": "The wise guardian of the crossroads.",
      "img": ""
    }
  ],
  "blackboard": [
    {
      "id": "var_gold_001",
      "name": "Gold",
      "value": {
        "type": "number",
        "value": 50
      }
    },
    {
      "id": "var_accepted_quest_001",
      "name": "Accepted Quest",
      "value": {
        "type": "boolean",
        "value": false
      }
    }
  ],
  "beats": [
    {
      "_id": "beat_welcome_001",
      "name": "Elder - Welcome",
      "autoChoice": false,
      "lines": [
        {
          "id": "line_welcome_001",
          "characterId": "char_elder_001",
          "txt": "Greetings, traveler. Welcome to the Poetix crossroads.",
          "logic": "&&",
          "conditions": [],
          "results": []
        },
        {
          "id": "line_welcome_002",
          "characterId": "char_elder_001",
          "txt": "You carry {{Gold}} gold coins in your satchel. The road ahead is perilous.",
          "logic": "&&",
          "conditions": [],
          "results": []
        }
      ],
      "choices": [
        {
          "id": "choice_001",
          "txt": "Tell me of the peril ahead.",
          "nextBeatId": "beat_lore_001",
          "logic": "&&",
          "conditions": [],
          "results": []
        },
        {
          "id": "choice_002",
          "txt": "I need supplies. Can you spare any coin?",
          "nextBeatId": "beat_gift_001",
          "logic": "&&",
          "conditions": [
            {
              "storyVarId": "var_gold_001",
              "operator": "<=",
              "value": "100"
            }
          ],
          "results": []
        },
        {
          "id": "choice_003",
          "txt": "I am ready for anything. Farewell.",
          "nextBeatId": "beat_farewell_001",
          "logic": "&&",
          "conditions": [],
          "results": []
        }
      ]
    },
    {
      "_id": "beat_lore_001",
      "name": "Elder - Peril Lore",
      "autoChoice": false,
      "lines": [
        {
          "id": "line_lore_001",
          "characterId": "char_elder_001",
          "txt": "Beyond the mist lies the Whispering Grove. Ancient relics await those bold enough to claim them.",
          "logic": "&&",
          "conditions": [],
          "results": []
        },
        {
          "id": "line_lore_002",
          "characterId": "char_elder_001",
          "txt": "Will you heed my call and investigate the ancient ruins?",
          "logic": "&&",
          "conditions": [],
          "results": []
        }
      ],
      "choices": [
        {
          "id": "choice_accept_quest",
          "txt": "I will venture into the grove.",
          "nextBeatId": "beat_quest_accepted_001",
          "logic": "&&",
          "conditions": [],
          "results": []
        },
        {
          "id": "choice_decline_quest",
          "txt": "Perhaps another time.",
          "nextBeatId": "beat_farewell_001",
          "logic": "&&",
          "conditions": [],
          "results": []
        }
      ]
    },
    {
      "_id": "beat_gift_001",
      "name": "Elder - Coin Gift",
      "autoChoice": false,
      "lines": [
        {
          "id": "line_gift_001",
          "characterId": "char_elder_001",
          "txt": "A modest sum, but it may save your life. Take this gift.",
          "logic": "&&",
          "conditions": [],
          "results": [
            {
              "storyVarId": "var_gold_001",
              "action": "add",
              "value": "25"
            }
          ]
        },
        {
          "id": "line_gift_002",
          "characterId": "char_elder_001",
          "txt": "Now you carry {{Gold}} gold coins. Spend them wisely!",
          "logic": "&&",
          "conditions": [],
          "results": []
        }
      ],
      "choices": [
        {
          "id": "choice_gift_thanks",
          "txt": "Thank you, Elder. Farewell.",
          "nextBeatId": "beat_farewell_001",
          "logic": "&&",
          "conditions": [],
          "results": []
        }
      ]
    },
    {
      "_id": "beat_quest_accepted_001",
      "name": "Elder - Quest Accepted",
      "autoChoice": false,
      "lines": [
        {
          "id": "line_quest_accepted_001",
          "characterId": "char_elder_001",
          "txt": "May fortune favor your blade.",
          "logic": "&&",
          "conditions": [],
          "results": [
            {
              "storyVarId": "var_accepted_quest_001",
              "action": "set",
              "value": "true"
            }
          ]
        }
      ],
      "choices": []
    },
    {
      "_id": "beat_farewell_001",
      "name": "Elder - Farewell",
      "autoChoice": false,
      "lines": [
        {
          "id": "line_farewell_001",
          "characterId": "char_elder_001",
          "txt": "Safe journeys, traveler. Return whenever you need counsel.",
          "logic": "&&",
          "conditions": [],
          "results": []
        }
      ],
      "choices": []
    }
  ]
}
