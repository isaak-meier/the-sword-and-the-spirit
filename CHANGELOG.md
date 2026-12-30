# Changelog

## Unreleased

First run in Unity 6000.7.1f1 on an M1 MacBook Air, 2026-12-23.

### Added
- The mage flies like a bird, on wings of light: beats that throw her up, gliding, dives that turn into speed, and wind in her ears. She stops anywhere in the air and sits down there cross-legged, and she can land, walk and stand on columns (`fly_` in `feel.txt`)
- The spirit tree is a place to go into. Portals open at the tips of its branches, and inside a mage gathers mana by clicking three to five dots as their rings close. Every visit grows a branch and a new portal. Drinking from blossoms is gone, and so are its settings (`tree_mana`, `tree_reach`, `tree_time`, `tree_step`, `tree_back`); the new ones start with `dive_`
- Combos in the spirit of Melee. Hits throw the other swordsman, further the more he is hurt, and walking, standing or stepping back as you swing decides where. A hit that lands goes into the next one with any weapon, or into a jump or a dash. You can hit him in the air, off walls and off the ground. Whoever is being thrown can bend his flight. The combo test can start him fresh, hurt or nearly down (R)
- Quicksand: a card that slows the enemy swordsman, with arms of sand that take hold of his legs until he tears loose
- The air shield: a card that stops arrows, spells and blades from the front and above, open behind. It stays where it was cast
- Pages of the mage's book hold any number of cards. With more than four they lie in two rows, and 5 and 6, or the triggers, choose the new ones while chaining
- Split screen for two to four people on one computer, on M or by holding Menu. Against each other, or side by side against the computer, which plays whoever is left. Each person has the keyboard and mouse or a controller, half the screen, and their own help text, rumble and slow-motion escape
- Card chains for the mage. F puts the chosen card on the chain; holding F and typing page and card builds long ones quickly. A click casts the next, holding it casts them all, faster than one by one. Cards are paid for as they leave, and a chain stops where the mana does
- Two ways to end a round. Someone thrown on his back can be finished: get close and press E for a leap and a stab through the heart. He still gets his moment to roll away from the blade. And the cut that takes the last of someone's health is now one slice across the neck, in slow motion, with a little blood. The enemy does both to you. `kill_moves`, `blood` and `kill_camera` in `feel.txt` turn them off or down
- Someone on his back stays down a little longer (`down_time`, 1.3 seconds), so there is time to reach him
- The mage plays cards: three pages, ten spells. New ones are the lance, the comet, a pillar as tall as you want, a wall as long as you want, the quake, a boulder you steer, and minions: swordsmen, bowmen and birds. They are real cards in her book: turn the page, choose one, and she pulls it out and burns it. Cast any of them as often as your mana lasts
- Mana, and the spirit tree it comes from. Only mages see the tree. It starts as a sapling and grows across the arena as they use it
- Minions take orders: the swordsman, the mage or a place to hold
- A mark the mage can jump back to, which the other mage can find and trap
- The jump smash: press the finisher in the air and he comes down sword first. Whoever is under the blade is thrown, the edge of it staggers, and it hits harder the higher you start. A guard stops it, at a price. Sword only, and the enemy does not know it yet
- A combo test, on C or as a practice partner. He takes everything and comes back for more, while the screen lists every hit, the damage, how far he flew and how early or late each click was. Your breath refills after every try
- Jumping costs breath (`jump_breath`, `super_breath`), and out of breath you cannot jump
- Finishers throw about 60% further, and every hit in the combo before one adds more (`finish_knock`, `finish_push`, `finish_lift`)
- Xbox and PlayStation controllers, for everything in the game. The triggers guard and strike, so your thumb can stay on the camera, and the shoulders change weapon. It shakes with hits, blocks and your heartbeat, and the words on screen name its buttons while you use it
- A lefty mode, on L: arrow keys and the keys around them, with or without the mouse buttons swapped
- Sword fights are about timing now, not clicking fast. A cut that hits nothing leaves you open. A combo goes on only if you click as the blade lands, and drops if you click too early or twice. `duel_rules = 0` in `feel.txt` brings the old combat back
- Finishers. E ends a combo at any point, goes through a guard, and throws the other swordsman further the longer the combo was. Hold A, D or S to bring it from the left, the right or below. Steer while you fly, and press Space, dash or guard just before the ground to land on your feet
- The deadly moment: when a finisher is about to land on you, time slows and the point of the blade becomes a dot. Move the crosshair onto it and click to parry, or press W, A, S or D to dodge. Only one of the four is right: away from the blade. The enemy parries and dodges yours too
- Breath replaces the guard bar. Cuts, dashes, dodges and blocks spend it, standing back brings it back, and at zero you cannot attack or dash for a moment. The enemy has one too, under his health
- Feints: right click early in a swing takes it back
- Standoffs: when both hold still up close, the view closes in and the music fades. Stay calm long enough and your blade glints: the first cut after that hits harder
- The enemy fights by the same rules: he waits, comes in for a short exchange, feints, backs off to breathe, and punishes misses and people who only guard
- A training partner who only finishes, from a different side each time, with the right key lit up. T, fourth in the list
- Nine new sword moves in the animation workshop: finishers from the right, left and below, four dodges, the parry, and being out of breath
- Sounds for all of it: time slowing, a heartbeat, a note that climbs with the combo, slips, glints and lost breath
- A training partner: the enemy swordsman, alone, with no rounds and no mages. T changes what he does: stands still, guards, swings on a beat, dodges and punishes misses, or fights for real. After that come the sandbag and the sandbag that swings. He heals when left alone and gets up when he goes down
- A spear, on 3. Left click jabs twice, then a third, much longer jab. Right click spins it like a staff to block. E sweeps the feet: no guard stops it, it knocks whoever it catches on their back, and a jump clears it. All its numbers are in `feel.txt` under Spear
- Q throws the spear as a beam that strikes at once, at whoever is nearest to where he looks. Hold Q to aim it. It stands where it lands and comes back out of light after `spear_back` seconds (2.5); until then he can move, dash and change weapons, but not attack or block
- The spear has its own stand, walk, run, dash, spin, jump and attacks, on a Spear tab in the animation workshop, where his hands can slide along the shaft. Older `moves.txt` files load and gain them
- The computer jumps over sweeps it sees coming, and raises its guard when it sees a throw being aimed
- A new spell book for the mage: worn leather and gold, a thick block of ragged pages, and loose sheets that stir when she casts. Every spell has its own two handwritten pages, and she turns to them
- `sound_volume` sets how loud all sound effects are together. They are 20% quieter than before
- A new sound for sword hits, from a recording. The old one was far louder than the rest and distorted
- A perfect shot is a beam of white light: dead straight, no drop, and it strikes the moment he lets go
- The mages' stones stay until someone cuts them down. Each mage can have `stone_most` (10) standing, and one more sends her oldest back into the ground. Raised close together, they line up side by side. `stone_life` can still give them a time limit
- The arm that holds the bow can be posed until its elbow locks
- A sharper picture: the game draws every pixel of the screen (`sharpness = 1`) and still lowers that by itself if it falls below 60 frames a second. In the editor, Unity's Game view no longer draws at half size on Retina screens
- However the archer is posed, he turns as a whole until the arrow on the string points at the dot, and looks at it. The arrow leaves from the string instead of the middle of his chest
- The bow can be animated: a tab of its own in the workshop turns and tips it at any point in a shot, bends the limbs, pulls the string, and lays a hand or an arrow on the string while he carries it. After a shot it now turns, tips forward and sinks. `bow_follow` sets how long that takes. Older `moves.txt` files load and gain the follow-through
- Legs in the animation workshop: drag either foot, or set how wide and long the stance is, where the feet sit under him, and how far toes and knees turn out. Older `moves.txt` files still load
- A bow, on 2. Click for a quick, loose shot, or hold right click to aim and left click to draw. A longer draw hits harder, and letting go the moment it reaches full draw is a perfect shot. All its numbers are in `feel.txt` under Bow
- Arrows fall a little as they fly, stick in stone and the sandbag, and can hit swordsmen, mages and spirits. A guard stops one, a parry or a perfect shield sends it back
- The computer guards, dodges or parries arrows it sees in time, and closes in faster on an archer
- The bow has its own stand, walk, run, dash, jump charge, rise and fall, on a Bow tab in the animation workshop, where the bow itself can be turned too. It falls with him when he is knocked out
- The camera can look almost straight up, and comes in close behind him to do it. Up on a column it sits as high as it does on the floor
- Square tops are ground: land on the arena's tall columns and on the mage's stones, fight up there, walk or get knocked off. Cuts never carry you over the edge
- Every column can be cut down. `column_strikes` cuts (3) fell one; it topples away from the cut, breaks up, and rises again after `column_back` seconds (25) or at the next round. Cut stone has no square top, so nobody can stand on it
- The computer jumps up after anyone who hides on a column, and stars can be aimed at them
- A soundtrack for matches. It starts from the top with every new match. `battle_volume` sets how loud it is
- A soundtrack for practice mode. It loops in time, fades out for a match and picks up where it left off. `music_volume` sets how loud it is
- Menu items in Unity that open `feel.txt` and `moves.txt`, under The Sword and The Spirit
- Three stances for the swordsman, chosen by what you hold as you swing: W steps in, nothing keeps the feet planted, S cuts ahead of the camera while stepping back
- Five swords to choose from, for you and for the enemy: round, slim, winged, crown and cross. They all swing the same
- Animation workshop (K): pause on any of the swordsman's moves, scrub it in slow motion, and pose him by dragging his hands and the sword tip. Saves to `moves.txt`
- A blocked cut rebounds: the blade springs back, and the attacker cannot attack again until it settles
- Damage numbers over whoever is hit: yellow for damage you deal, red for damage you take
- Hits, heavy hits, blocks, parries and guard breaks each have their own flash, words, camera kick and sound. Hurt fighters flash white
- A full set of sounds, placed in the arena by direction and distance. Replace any of them by file name
- An enemy team: a swordsman and a mage who play by your rules. He guards, parries, punishes button mashing and super jumps at your mage. She casts, shields and drifts
- Matches: health, knockouts in slow motion, first to two rounds. P switches to practice with the sandbag
- The computer plays whichever of your two characters you are not playing
- Hits stagger, heavy cuts throw, and a full combo into a raised guard bounces off
- The mage can throw stars at the other mage. Magic knocks a mage down; the sword finishes her
- Red rings show where enemy magic will land, and a glint shows when an enemy cut is coming
- The picture gets slightly less sharp if the game drops below 60 frames a second
- The sword cuts the mage's stones along the line of the blade. A side cut leaves a stump, a second cut or an overhead clears it
- Enemy spirits (R): hoppers go for the swordsman, hunters fly up and ram the mage. Swords, stars, stones and friendly spirits all hurt them
- The mage's shield: hold right click. Raised just in time, it throws the attacker back
- Three hits knock the mage down for a few seconds
- The mage, first try: Tab switches to her. First person, floating high above the arena, spell book in the left hand, right hand casting
- Three spells: a star that does damage, a stone that rises from the floor and blocks or launches, a spirit that fights by itself
- Super jump: charge it from guard with Space, steer and glide in the air, land with a shockwave
- Left click plays a three-strike combo: down, back across, then a heavier overhead
- Real footsteps: planted feet stay put, the body dips, sways and leans, and each cut steps in
- Footstep sounds
- Painted daylight stage: sky, stone arena, banners, cel shading, glow
- The swordsman as a real 3D figure, with cloth scarf and sash
- Slash trails, sparks, flashes and dust
- Tests for cut timing, reach, parrying and repeatability

### Fixed
- The sword was upside down: its blade curved toward the wrong side. The new swords are straight and the same on both sides
- Play showed an empty screen when Unity had opened a blank scene, as it can after a crash. Play now always starts the game
- The game ran at about 50 frames a second on an M1 MacBook Air. Models carry about a tenth of the triangles with the same look, the floor shader does less work, and the picture is drawn at 85% and sharpened up
- R no longer restarts a match
- The mage's hands: one smooth model each instead of loose parts, with clean colours on the hands, sleeve and book
- Pillars and raised stones no longer block the camera
- The floor no longer has a visible edge from high up
- The scarf and sash no longer thrash at high frame rates or flip over when moving sideways
- The daylight scene opened empty, because the art list was lost while the scene was being created
- Background rocks no longer hide the sky

### Changed
- The swordsman's moves are key poses in `moves.txt` instead of formulas. The timing and rules of the fight are the same
- New run: the left arm swings from the shoulder with a bent elbow, the sword trails behind
- New cuts: the hips turn first, the hands lead and the blade whips through. The thrust is a one-handed lunge
- He has wrists, his waist twists, and one move flows into the next without a jump
- The arena is about half again as wide, and in a match the camera stands further back
- The combo is faster, and starts over after a pause of about two thirds of a second
- Moved from a grey-box prototype to a full project on Unity's Universal Render Pipeline
- Work continues in Unity; the Unreal copy stays in the history

## Prototype, 2026-12-23

- Movement, three cuts, guard, parry and a sandbag, built in Unity and Unreal to compare feel
