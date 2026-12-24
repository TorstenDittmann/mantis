"""Who comes into the house and what they say. record.py reads this, and Voices.cs in the game reads voices.txt."""

VOICES = {
    "tom": ("A frightened nineteen year old boy, thin light voice, breathy, nervous, working class London accent",
            "I don't like it here, Wick. My sister said nobody ever came out of this house. Can we not just take the silver and go?"),
    "wick": ("An old thief in his sixties, hoarse smoky whispering voice, dry humour, slow, working class London accent",
             "Forty years I've done houses, boy. The dark never hurt nobody. Mind the third stair, it talks."),
    "barlow": ("A big gang boss in his forties, very deep gruff voice, impatient, menacing, Yorkshire accent",
               "Two men went in at midnight and neither came out. Somebody in this house is going to be very sorry about that."),
    "finch": ("A small sly man in his thirties, high nasal reedy voice, quick and jittery, London accent",
              "I heard something. I did, I heard something. Up there, above the lamp. No, don't look at me like that."),
    "ned": ("A calm soft-spoken man in his thirties, warm low voice, gentle, Irish accent",
            "Easy now. It's an old house and old houses talk. Keep your light low and keep your voice lower."),
    "harrow": ("An elderly clergyman, educated, cold and precise, dry low voice, slow, upper class English accent",
               "It does not breathe, and it does not sleep. It has one heart, and it hides it. Find the heart, and I shall burn it."),
    "pike": ("A former army sergeant in his forties, clipped hard voice, loud and disciplined, Scottish accent",
             "Lamps up. Eyes on the ceiling. Nobody walks alone. If it moves, you shoot it."),
    "oakes": ("A heavy slow farm hand in his thirties, thick dull deep voice, simple, West Country accent",
              "I can't see nothing up there. It's all black. Mister Pike? Where did you go?"),
}

QUIET, ALOUD, AFRAID = "hushed, close, wary", "calling out through a dark house, loud", "terrified, screaming in panic, out of breath"
KINDS = {
    "mutter": "quietly to himself, under his breath", "hear": "startled whisper, tense", "calm": "relieved, under his breath, unsure", "dark": "alarmed, tense, hushed",
    "call": ALOUD, "search": "threatening but afraid, tense", "see": "shouting in terror, loud, sudden", "body": "horrified, voice breaking", "panic": AFRAID,
    "lure": "very quiet, close whisper, strangely calm, slow, hollow, uncanny", "find": "pleased, quiet",
}

LINES = {
    "tom": {"mutter": ["In and out, he said. In and out.", "Don't look at the pictures. Don't look."], "hear": ["What was that?", "Wick? Was that you?"], "calm": ["Rats. It's only rats."],
            "dark": ["The light... who put out the light?"], "call": ["Wick? Wick, where are you?", "Is somebody there?"], "search": ["I've got a knife! I have!"],
            "see": ["There! On the wall! On the wall!", "Oh God, it's looking at me!"], "body": ["Oh no. No, no, no."], "panic": ["Let me out! Please, let me out!", "Help me! Somebody, help me!"],
            "lure": ["Over here. I found something.", "Come and see. It's all right."], "find": ["Real silver, that is."]},
    "wick": {"mutter": ["Forty years, and never a house so quiet.", "Now where would I keep my silver?"], "hear": ["Hush. Listen.", "That weren't the wind."], "calm": ["Old boards. That's all."],
             "dark": ["Now that ain't no draught."], "call": ["Tom? Stop playing about, boy.", "Tom! Answer me!"], "search": ["Come out, whoever you are. We'll be gone by morning."],
             "see": ["Mother of God... up there!", "Get off! Get away from me!"], "body": ["Oh, you poor devil. What did this?"], "panic": ["Open the door! Open the bloody door!", "It's in here! It's in here with us!"],
             "lure": ["Come here, boy. Quiet now.", "This way. Mind the stair."], "find": ["There's my beauty."]},
    "barlow": {"mutter": ["Somebody's going to pay for this.", "Keep it together. Keep it together."], "hear": ["Who's there?", "Quiet! Something moved."], "calm": ["Nothing. This house has got us all jumping."],
               "dark": ["Who's touching them lamps?"], "call": ["Finch! Ned! To me!", "Sound off! Where are you?"], "search": ["Come out here and face me!"],
               "see": ["There it is! Get your light on it!", "On the ceiling! It's on the ceiling!"], "body": ["What in hell does that to a man?"], "panic": ["Out! Everybody out!", "Get it off me! Get it off!"],
               "lure": ["Get over here. Now.", "I found them. Come and look."], "find": ["That'll fetch a price."]},
    "finch": {"mutter": ["I don't like this. I don't like this one bit.", "Nice house. Lovely house. Nobody home."], "hear": ["There! Did you hear that?", "What's that? What's that?"], "calm": ["Pipes. It's the pipes. Course it is."],
              "dark": ["It went out. It just went out!"], "call": ["Mister Barlow? Mister Barlow!", "Ned? Say something, Ned!"], "search": ["I can see you! I can't, but I can!"],
              "see": ["It's up there! It's up there!", "Shine it! Shine it! Shine it!"], "body": ["He's dead. He's dead, he's dead!"], "panic": ["I want to go home! I want to go home!", "Don't leave me here! Don't leave me!"],
              "lure": ["Psst. Up here.", "You have to see this."], "find": ["Oh, very nice. Very nice."]},
    "ned": {"mutter": ["Easy. Easy now, Ned.", "Hail Mary, full of grace."], "hear": ["Did you hear that?", "Something's breathing."], "calm": ["Only the house settling."],
            "dark": ["Lamp's gone. Stay calm."], "call": ["Finch? Where've you got to?", "Lads? Answer me, lads."], "search": ["We don't want trouble. Show yourself."],
            "see": ["Jesus, Mary and Joseph!", "Above you! It's above you!"], "body": ["Ah God, no. God rest him."], "panic": ["Run! Run, for God's sake!", "It has me! It has me!"],
            "lure": ["It's only me. Come closer.", "There's a light in here. Come."], "find": ["Would you look at that."]},
    "harrow": {"mutter": ["It knows that we are here.", "Where have you hidden it?"], "hear": ["Be still. It is close.", "Do you hear it? It has claws."], "calm": ["It is testing us."],
               "dark": ["Light that lamp again. At once."], "call": ["Pike! Report!", "Stay together, you fools!"], "search": ["I know what you are. Come into the light."],
               "see": ["There! In the name of God, there!", "Burn it! Hold the light on it!"], "body": ["It has fed. Do not touch him."], "panic": ["Keep back! Keep away from me!", "No! Not into the dark!"],
               "lure": ["Come. I have found the heart.", "Put down your light, my son."], "find": ["The heart. I have it!"]},
    "pike": {"mutter": ["Check the corners. Check above.", "Eight years a soldier, for this."], "hear": ["Contact. Somewhere above.", "Hold. Hold still."], "calm": ["Clear. Move on."],
             "dark": ["Lamp out! Eyes open!"], "call": ["Oakes! Where are you, man?", "Canon! Stay in the light!"], "search": ["Show yourself, or I shoot!"],
             "see": ["Contact! On the ceiling!", "There! Fire! Fire!"], "body": ["Man down. God, look at him."], "panic": ["Fall back! Fall back to the door!", "I can't see it! I can't see it!"],
             "lure": ["All clear. Come forward.", "Oakes. On me."], "find": ["Found something here."]},
    "oakes": {"mutter": ["It's dark. It's awful dark.", "I should've stayed on the farm."], "hear": ["What's that noise?", "Is that a dog?"], "calm": ["Must've been the wind, then."],
              "dark": ["Light's gone out. Mister Pike? Light's gone out."], "call": ["Mister Pike? Mister Pike, sir?", "Where's everybody gone?"], "search": ["You come out of there!"],
              "see": ["It's got no face! It's got no face!", "There! Up there! Look at it!"], "body": ["He's all cold. Mister Pike, he's cold."], "panic": ["Mother! Mother!", "Don't let it take me! Don't let it!"],
              "lure": ["I'm here. I'm over here.", "Come and help me. Please."], "find": ["Is this it? I think this is it."]},
}

# What they say to each other at the door and on the way: act, who, words, direction.
STORY = [
    ("one.1", "wick", "Door's open. Now who leaves a door open, in a night like this?", "hushed, dry, amused"),
    ("one.2", "tom", "Wick... they say the last lot never came out.", "hushed, scared"),
    ("one.3", "wick", "They say all sorts. You take the left, I take the right. Silver first.", "hushed, dry, calm"),
    ("two.1", "barlow", "Wick? Tom? You two better be dead.", "calling out through a dark hall, angry, loud"),
    ("two.2", "finch", "Don't say that. Don't say that in here, Mister Barlow.", "hushed, jittery"),
    ("two.3", "barlow", "Light every lamp in this house. I want to see what I'm hitting.", "loud, commanding, angry"),
    ("three.1", "harrow", "There. You see the marks on the ceiling? It walks there.", "quiet, cold, fascinated"),
    ("three.2", "pike", "How do you kill it, Canon?", "low, tense"),
    ("three.3", "harrow", "You do not. You find its heart. It is in this house, in a box of iron. And I shall burn it.", "slow, cold, certain"),
    ("three.4", "harrow", "I have it. To the fire! Bring it to the fire!", "loud, triumphant, urgent"),
    ("three.5", "harrow", "Burn. Burn, and let this house be empty.", "slow, solemn, exalted"),
    ("escaped.1", "tom", "It's real! It's real! Shut the door!", "shouting outside, sobbing, running away"),
]

CRIES = {  # Without words: a direction for each throat, and what the model reads.
    "gasp": ("a man gasps sharply in terror, one short intake of breath", "Hah!"), "whimper": ("a terrified man whimpers and sobs quietly, breath shaking", "Hh... hh... oh... hh..."),
    "scream": ("a man screams in mortal terror, long, raw, throat tearing", "Aaaaaaaaah!"), "choke": ("a man's scream is cut off and he chokes, gurgling", "Aaagh! Gaah... aah... aah..."),
    "grunt": ("a man grunts hard as something hits him", "Ugh!"),
}

def everything():
    """(id, who, direction, words)"""
    for id, who, says, how in STORY: yield id, who, how, says
    order = ["see", "panic", "hear", "lure", "call", "dark", "body", "search", "calm", "mutter", "find"]
    for kind in order:
        for who, kinds in LINES.items():
            for i, says in enumerate(kinds[kind]): yield f"{who}.{kind}.{i}", who, KINDS[kind], says
    for who in VOICES:
        for cry, (how, says) in CRIES.items(): yield f"{who}.{cry}.0", who, how, says
