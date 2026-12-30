// The rules of the sword fight: movement, cuts, guard, sandbag, camera and poses.
// Knows nothing about Unity. It runs in fixed steps of 1/120 second, so the same inputs always give the same fight.
// Units: metres, seconds, degrees. x = right, y = up, z = forward. Yaw turns clockwise seen from above.
using System;
using System.Globalization;

namespace SwordAndSpirit.Core
{
public static class M
{
    public static float Sin(float v) { return MathF.Sin(v); }
    public static float Cos(float v) { return MathF.Cos(v); }
    public static float Exp(float v) { return MathF.Exp(v); }
    public static float Log(float v) { return MathF.Log(v); }
    public static float Sqrt(float v) { return MathF.Sqrt(v); }
    public static float Abs(float v) { return MathF.Abs(v); }
    public static float Atan2(float a, float b) { return MathF.Atan2(a, b); }
    public static float Min(float a, float b) { return MathF.Min(a, b); }
    public static float Max(float a, float b) { return MathF.Max(a, b); }
    public static int Low(int a, int b) { return a < b ? a : b; }
}
public struct Controls
{
    public float moveX; public float moveY;      // camera-relative stick, -1..1
    public float lookX; public float lookY;      // camera turn this frame, degrees
    public bool light; public bool heavy; public bool thrust; public bool dash; public bool jump; // pressed this frame
    public bool block; public bool jumpHeld; public bool lightHeld; public bool thrustHeld; // held
    public bool swap; public int spell; public int weapon; // weapon = 1 sword, 2 bow, 3 spear, 0 = no change. swap = change character. spell = 1, 2 or 3 to pick one, 0 = no change
    public bool foes;                            // turn enemy spirits on or off
    public int card; public int cardStep; public int cardOn; // the mage: open page 1 to 3, again for its next card. cardStep = one card on or back. cardOn = the same, but only on this page
    public bool chain; public int chainPage; public int chainCard; // put the chosen card on the chain. Or by number: turn to a page, then add one of its cards, both from 1
    public bool unchain; public bool unchainHeld; // take the last one off again. Held: all of them
    public bool sink;                            // held: the mage drifts down
    public bool pad;                             // a controller is in use
    public bool mouseLook;                       // look came from a mouse (the no-dot mode reads flicks from it)
}

public struct V
{
    public float x; public float y; public float z;
}

// One piece of the figure, stretched from a to b
public struct Bone
{
    public V a; public V b; public V up;   // up = which way its top side faces
    public float w;                        // width
}

public partial class Sim
{
    // Defaults. feel.txt overrides these while the game runs.
    public float aim_dot = 2.0f; // 2 = the dot shows only while you hold guard, and cuts from guard go to it. 1 = always. 0 = never
    public float cut_angle = 0.0f; // from guard: 0 = left or right cuts. 1 = click while swiping, any angle. 2 = draw the cut with left click held
    public float cut_queue = 3.0f; // drawing only: how many cuts can wait their turn
    public float draw_help = 15.0f; // drawing only: degrees a line may miss the bag and still count. 0 = strict
    public float draw_min = 0.05f; // drawing only: shortest line that counts, as a share of half the screen height. Shorter is a level cut
    public float swing_look = 0.4f; // only when cut_angle is 1: how much the mouse turns the camera during a cut. 1 = fully, 0 = not at all
    public float run_speed = 7.5f; // top running speed, metres per second
    public float accel = 80.0f; // how hard you push off. Higher = snappier starts
    public float decel = 65.0f; // how hard you stop. Lower = icier
    public float air_accel = 28.0f; // steering while airborne
    public float turn_rate = 1200.0f; // degrees per second the body turns
    public float jump_speed = 9.0f; // take-off speed
    public float gravity = 26.0f; // pull on the way up
    public float fall_gravity = 1.45f; // extra pull on the way down. Higher = less floaty
    public float short_hop = 0.5f; // speed kept if you let go of jump early
    public float coyote = 0.08f; // seconds you can still jump after leaving the ground
    public float dash_speed = 20.0f; // metres per second
    public float dash_time = 0.15f; // seconds
    public float dash_cooldown = 0.22f; // seconds before the next dash
    public float dash_exit_speed = 9.0f; // speed you come out with if you hold a direction
    public float input_buffer = 0.15f; // seconds an early press is remembered
    public float super_charge = 0.9f; // seconds of holding Space, in guard, for a full charge
    public float super_height = 30.0f; // metres a full charge takes you up. The tall pillars are 7.5
    public float super_least = 0.25f; // share of that height from the quickest tap
    public float super_gravity = 22.0f; // pull during the flight. Lower = longer in the air
    public float super_hang = 0.4f; // pull at the very top, as a share of the above. Lower = floatier
    public float super_speed = 13.0f; // how fast you can steer through the air
    public float super_glide = 6.0f; // fastest you fall while holding Space on the way down
    public float super_slam = 6.0f; // how hard your landing throws the sandbag
    public float mage_speed = 9.0f; // how fast the mage drifts
    public float fly = 1.0f; // mage: 1 = she flies like a bird, can sit in the air and walk. 0 = the old drifting
    public float mage_walk = 4.6f; // mage: how fast she walks, metres per second
    public float fly_jump = 8.5f; // flying: how hard a beat of her wings throws her up, metres per second
    public float fly_push = 2.2f; // flying: how much speed it gives her forward as well
    public float fly_every = 0.42f; // flying: seconds between beats while you hold the key
    public float fly_fall = 13.0f; // flying: how quickly that wears off. Lower = floatier
    public float fly_sink = 0.8f; // flying: how fast she sinks while she glides. Standing still in the air she does not sink at all
    public float fly_turn = 4.0f; // flying: how quickly she picks up speed and turns. Lower = heavier, longer curves
    public float fly_stop = 3.2f; // flying: how quickly she comes to a stop when you let go. Lower = drifts on for longer
    public float fly_dive = 17.0f; // flying: fastest dive, metres per second
    public float fly_swoop = 0.75f; // flying: share of the falling speed she flies on with as she comes out of a dive
    public float fly_fast = 19.0f; // flying: as fast as a dive can make her
    public float fly_carry = 2.6f; // flying: how quickly that extra speed fades, metres per second every second
    public float fly_sit = 0.9f; // flying: seconds of stillness before she sits down in the air
    public float fly_lean = 0.22f; // flying: how much the view leans into a turn. 0 = never
    public float fly_fov = 5.0f; // flying: how much wider the view gets at full speed, degrees. 0 = never
    public float mage_height = 13.0f; // metres above the arena where she starts
    public float star_damage = 14.0f; // star: also drives how hard the bag flies
    public float star_radius = 2.6f; // star: metres
    public float star_every = 0.45f; // star: seconds between casts
    public float stone_life = 0.0f; // stone: seconds it stands. 0 = until someone cuts it down
    public float stone_most = 10.0f; // stone: how many each mage can have standing, 1 to 11
    public float stone_launch = 15.0f; // stone: how hard it throws the swordsman if it rises under him
    public float stone_every = 1.0f; // stone: seconds between casts
    public float spirit_life = 14.0f; // spirit: seconds it stays
    public float spirit_damage = 3.0f; // spirit: per headbutt
    public float spirit_every = 1.2f; // spirit: seconds between casts
    public float bow_full = 0.85f; // bow: seconds of holding left click for a full draw
    public float bow_perfect = 0.16f; // bow: the sweet spot: seconds after reaching full draw in which letting go is perfect
    public float bow_critical = 1.8f; // bow: a perfect shot does this many times the damage
    public float bow_least = 6.0f; // bow: damage of the weakest aimed shot
    public float bow_damage = 22.0f; // bow: damage at full draw
    public float bow_speed = 62.0f; // bow: how fast an arrow flies at full draw, metres per second. Weak shots are slower
    public float bow_drop = 9.0f; // bow: how much arrows fall. The dot allows for it. 0 = dead straight
    public float bow_reload = 0.32f; // bow: seconds after an aimed shot before the next draw can start
    public float bow_follow = 0.35f; // bow: seconds the follow-through takes after letting go. Looks only
    public float bow_quick = 5.0f; // bow: damage of a quick shot, fired without aiming
    public float bow_quick_every = 0.38f; // bow: seconds between quick shots
    public float bow_spread = 6.0f; // bow: how far a quick shot can stray, degrees
    public float bow_mage = 0.6f; // bow: share of its damage an arrow does to a mage
    public float bow_move = 0.5f; // bow: share of run speed while aiming
    public float bow_zoom = 2.1f; // bow: how close the camera comes while aiming, metres behind you
    public float bow_look = 0.6f; // bow: look speed while aiming. 1 = the same as always
    public float column_strikes = 3.0f; // columns: sword cuts it takes to fell one
    public float column_back = 25.0f; // columns: seconds until a felled one rises again
    public float stone_strikes = 2.0f; // stone: sword cuts it takes to clear one away
    public float ward_max = 100.0f; // mage's shield: full strength
    public float ward_drain = 26.0f; // mage's shield: strength used per second while you hold it
    public float ward_regen = 18.0f; // mage's shield: strength regained per second
    public float ward_cost = 24.0f; // mage's shield: strength lost per hit it stops
    public float ward_perfect = 0.25f; // mage's shield: seconds after raising it that throw the attacker back
    public float card_every = 0.25f; // seconds between two spells
    public float chain_every = 0.17f; // the same for cards from a chain
    public float chain_most = 8.0f; // how many cards a chain can hold, 12 at the most
    public float mana_max = 100.0f; // most mana she can hold
    public float mana_start = 60.0f; // mana at the start of a round
    public float mana_trickle = 1.0f; // mana that comes back by itself, per second. The rest comes from the tree
    public float dive_dots = 3.0f; // spirit tree: dots in the little game inside it, at the start. One more after three branches, and another after seven
    public float dive_mana = 15.0f; // spirit tree: mana for a dot hit just as its ring closes. Close to it gives 70%, roughly 40%
    public float dive_least = 10.0f; // spirit tree: mana she comes out with even if she missed every dot
    public float dive_below = 0.8f; // spirit tree: she only goes in with less than this share of her mana, so she does not fall in by accident
    public float dive_reach = 3.0f; // spirit tree: how close to a portal pulls her in, metres
    public float dive_first = 0.95f; // spirit tree: seconds until the first dot has to be hit
    public float dive_beat = 0.46f; // spirit tree: seconds from one dot to the next. Lower = faster
    public float dive_ring = 0.75f; // spirit tree: seconds a ring takes to close. Lower = harder
    public float dive_size = 0.13f; // spirit tree: how big the dots are. 1 = half the height of the screen
    public float dive_perfect = 0.055f; // spirit tree: perfect = at most this many seconds early or late
    public float dive_good = 0.11f; // spirit tree: the same for good
    public float dive_okay = 0.19f; // spirit tree: the same for a click that still counts
    public float dive_sens = 0.03f; // spirit tree: how fast you point in there
    public float star_mana = 8.0f; // mana: star
    public float lance_mana = 14.0f; // mana: lance
    public float comet_mana = 30.0f; // mana: comet
    public float pillar_mana = 8.0f; // mana: pillar of the usual height
    public float pillar_more = 2.0f; // mana: every metre a pillar is taller than that
    public float wall_mana = 4.0f; // mana: every stone in a wall
    public float sand_mana = 16.0f; // mana: quicksand
    public float sand_radius = 3.0f; // quicksand: how wide it is, metres from the middle
    public float sand_time = 9.0f; // quicksand: seconds it stays
    public float sand_slow = 0.40f; // quicksand: share of his speed left while he wades. With hands round his legs it is a good third less again
    public float sand_grab = 0.35f; // quicksand: seconds in it before the arms have him
    public float gale_mana = 20.0f; // mana: air shield
    public float gale_radius = 2.6f; // air shield: how big it is, metres from the middle
    public float gale_time = 9.0f; // air shield: seconds it stays
    public float gale_health = 100.0f; // air shield: how much it can take. An arrow costs it 10 to 20, a cut 15, a star 24, a comet 70
    public float quake_mana = 25.0f; // mana: quake
    public float boulder_mana = 22.0f; // mana: boulder
    public float swordman_mana = 16.0f; // mana: a swordsman
    public float bowman_mana = 18.0f; // mana: a bowman
    public float bird_mana = 14.0f; // mana: a bird
    public float lance_damage = 20.0f; // lance: damage. It is there at once
    public float lance_width = 0.55f; // lance: how far off you may aim, metres
    public float comet_damage = 48.0f; // comet: damage in the middle
    public float comet_radius = 4.2f; // comet: metres
    public float comet_time = 1.35f; // comet: seconds it falls
    public float pillar_most = 10.0f; // pillar: tallest it can be, metres
    public float pillar_sens = 0.09f; // pillar: metres per degree you look up while you hold the button
    public float quake_damage = 14.0f; // quake: damage
    public float quake_radius = 5.0f; // quake: metres
    public float boulder_damage = 24.0f; // boulder: damage per hit
    public float boulder_time = 5.0f; // boulder: seconds you can steer it. Click to set it down hard
    public float boulder_speed = 15.0f; // boulder: how fast it flies, metres per second
    public float boulder_turn = 3.5f; // boulder: how sharply it turns. Lower = heavier
    public float swordman_health = 26.0f; // minions: how much a swordsman takes
    public float bowman_health = 16.0f; // minions: how much a bowman takes
    public float bird_health = 10.0f; // minions: how much a bird takes
    public float swordman_damage = 9.0f; // minions: damage of a swordsman's cut
    public float bowman_damage = 7.0f; // minions: damage of a bowman's arrow
    public float bird_damage = 6.0f; // minions: damage of a bird's dive
    public float bowman_every = 2.4f; // minions: seconds between a bowman's arrows
    public float bolt_speed = 19.0f; // minions: how fast their arrows fly
    public float minion_speed = 4.4f; // minions: how fast they run
    public float minion_turn = 0.7f; // minions: seconds between two of their attacks, all together. Lower = no mercy
    public float mark_mana = 10.0f; // teleport: mana a jump costs
    public float mark_every = 7.0f; // teleport: seconds between two jumps
    public float mark_sight = 7.0f; // teleport: how close a mage has to pass to notice a mark or a trap, metres
    public float trap_mana = 20.0f; // teleport: mana a trap costs
    public float mage_hits = 3.0f; // hits she can take before she is knocked out of the sky
    public float mage_down = 3.5f; // seconds she spends on the ground
    public float foe_health = 20.0f; // enemy spirit: strikes one and two do 10 each
    public float foe_every = 2.4f; // enemy spirit: seconds between arrivals
    public float foe_most = 3.0f; // enemy spirit: how many at once
    public float foe_hunt = 0.5f; // enemy spirit: share that fly up at the mage
    public float stone_damage = 8.0f; // stone: damage when it rises under an enemy
    public float guard_regen = 13.0f; // match: guard regained per second while you are not blocking
    public float guard_wear = 15.0f; // match: guard lost per blocked cut. Heavy cuts cost 1.6 times as much
    public float fighter_health = 260.0f; // swordsman: health
    public float mage_life = 60.0f; // mage: how much sword damage puts her out of the round
    public float rounds_to_win = 2.0f; // rounds needed to win the match
    public float round_wait = 1.8f; // seconds of getting ready before each round
    public float enemy_skill = 0.45f; // how good the enemy team is. 0 = sleepy, 1 = ruthless
    public float enemy_tell = 0.18f; // seconds of extra warning before the enemy swordsman's cuts. 0 = as fast as yours
    public float enemy_spell_tell = 0.45f; // seconds of extra warning before enemy spells land
    public float mage_pace = 2.0f; // seconds between a computer mage's spells, roughly
    public float foe_damage = 8.0f; // spirit: damage per bite, in a match
    public float partner_helps = 1.0f; // 1 = the computer plays your partner. 0 = your partner stands still
    public float partner_skill = 0.45f; // how good your partner is, 0 to 1
    public float stance_stop = 90.0f;   // standing or stepping back: how fast he stops running when he swings, metres per second, each second
    public float retreat_step = 1.0f;   // retreat stance: speed of the step back, as a share of the step forward the same cut would take
    public float retreat_most = 5.0f;   // retreat stance: fastest step back, metres per second
    public float sword = 3.0f;       // which sword you carry: 1 round, 2 slim, 3 winged, 4 crown, 5 cross. Looks only
    public float enemy_sword = 4.0f; // the same for the enemy
    public float sharpness = 1.0f; // how finely the picture is drawn before it is sharpened up to full size. 1 = every pixel, 0.6 = fastest
    public float smooth_fps = 1.0f; // 1 = lowers the picture sharpness a little if the game drops below 60 frames a second. 0 = never
    public float rebound_time = 0.5f; // a cut into a raised guard bounces off: seconds before you can attack again
    public float rebound_heavy = 0.7f; // the same for the third strike and the overhead
    public float rebound_guard = 0.45f; // share of the rebound after which you can raise your own guard
    public float rebound_push = 6.5f; // how hard the rebound throws you back, metres per second
    public float parry_stagger = 0.95f; // seconds a parried attacker is wide open
    public float hit_stop = 1.6f; // match: how long everything freezes on a hit, times the normal length. 1 = as in practice
    public float hit_kick = 1.0f; // how hard the camera reacts to hits. 0 = off
    public float hit_numbers = 1.0f; // 1 = damage numbers float up from whoever is hit. 0 = never
    public float hit_words = 1.0f; // 1 = shows Block, Parry and Guard break where they happen. 0 = never
    public float step_length = 1.0f; // 1 = natural. Higher = longer, slower strides
    public float strikes = 3.0f; // strikes in the left-click combo, 1 to 3. 0 = plain left and right cuts
    public float strike_window = 0.10f; // seconds after a strike in which the next click continues the combo
    public float strike_buffer = 0.4f; // seconds an early click is remembered during a strike
    public float side_windup = 0.08f; // seconds before the blade moves
    public float side_active = 0.10f; // seconds the blade is dangerous
    public float side_recovery = 0.26f; // seconds to return to neutral
    public float side_cancel = 0.18f; // share of recovery before the next cut can start
    public float side_lunge = 3.5f; // forward speed during the cut
    public float side_reach = 2.1f; // metres
    public float side_arc = 130.0f; // dot only: degrees covered, centred on the dot
    public float side_damage = 10.0f; // also drives camera shake
    public float side_knock = 5.0f; // how hard the bag flies
    public float side_freeze = 0.05f; // seconds everything stops on hit
    public float third_windup = 0.15f; // seconds before the blade moves
    public float third_active = 0.11f; // seconds the blade is dangerous
    public float third_recovery = 0.40f; // seconds to return to neutral
    public float third_cancel = 0.50f; // share of recovery before the next cut can start
    public float third_lunge = 5.5f; // forward speed during the cut
    public float third_reach = 2.3f; // metres
    public float third_arc = 90.0f; // dot only: degrees covered, centred on the dot
    public float third_damage = 22.0f; // also drives camera shake
    public float third_knock = 9.0f; // how hard the bag flies
    public float third_freeze = 0.09f; // seconds everything stops on hit
    public float over_windup = 0.30f; // seconds before the blade moves
    public float over_active = 0.11f; // seconds the blade is dangerous
    public float over_recovery = 0.36f; // seconds to return to neutral
    public float over_cancel = 0.5f; // share of recovery before the next cut can start
    public float over_lunge = 2.5f; // forward speed during the cut
    public float over_reach = 2.2f; // metres
    public float over_arc = 16.0f; // dot only: degrees of forgiveness either side of the dot, combined
    public float over_damage = 28.0f; // also drives camera shake
    public float over_knock = 3.5f; // how hard the bag flies
    public float over_freeze = 0.10f; // seconds everything stops on hit
    public float thrust_windup = 0.17f; // seconds before the blade moves
    public float thrust_active = 0.09f; // seconds the blade is dangerous
    public float thrust_recovery = 0.28f; // seconds to return to neutral
    public float thrust_cancel = 0.45f; // share of recovery before the next cut can start
    public float thrust_lunge = 12.0f; // forward speed during the cut
    public float thrust_reach = 2.6f; // metres
    public float thrust_arc = 10.0f; // dot only: degrees of forgiveness either side of the dot, combined
    public float thrust_damage = 16.0f; // also drives camera shake
    public float thrust_knock = 8.5f; // how hard the bag flies
    public float thrust_freeze = 0.06f; // seconds everything stops on hit
    public float attack_move = 0.35f; // share of run speed you can steer with mid-cut
    public float aim_range = 4.0f; // dot only: metres within which the dot gets a little help. 0 = off
    public float aim_angle = 5.0f; // dot only: how near the bag the dot must be to snap to it, degrees. 0 = no help
    public float jab_windup = 0.07f; // spear: seconds before the point can hurt
    public float jab_active = 0.07f; // spear: seconds the point is dangerous
    public float jab_recovery = 0.24f; // spear: seconds to return to neutral
    public float jab_cancel = 0.15f; // spear: share of recovery before the next jab can start
    public float jab_lunge = 3.0f; // spear: forward speed during the jab
    public float jab_reach = 2.6f; // spear: metres
    public float jab_damage = 8.0f; // spear: also drives camera shake
    public float jab_knock = 4.5f; // spear: how hard it pushes away whatever it hits
    public float longjab_windup = 0.17f; // spear: seconds before the point can hurt
    public float longjab_active = 0.1f; // spear: seconds the point is dangerous
    public float longjab_recovery = 0.42f; // spear: seconds to return to neutral
    public float longjab_cancel = 0.5f; // spear: share of recovery before the next jab can start
    public float longjab_lunge = 12.0f; // spear: forward speed during the jab
    public float longjab_reach = 3.4f; // spear: metres
    public float longjab_damage = 22.0f; // spear: also drives camera shake
    public float longjab_knock = 10.0f; // spear: how hard it pushes away whatever it hits
    public float sweep_windup = 0.28f; // spear: seconds before it can trip anyone
    public float sweep_active = 0.17f; // spear: seconds it is dangerous
    public float sweep_recovery = 0.42f; // spear: seconds to return to neutral
    public float sweep_cancel = 0.55f; // spear: share of recovery before the next move can start
    public float sweep_lunge = 2.0f; // spear: forward speed during the sweep
    public float sweep_reach = 2.6f; // spear: metres
    public float sweep_damage = 14.0f; // spear: also drives camera shake
    public float sweep_knock = 8.0f; // spear: how hard it throws whoever it trips
    public float sweep_down = 1.1f; // spear: seconds whoever it trips spends on the ground
    public float throw_windup = 0.24f; // spear: seconds to draw it back. Hold Q and he waits for you to aim
    public float throw_damage = 36.0f; // spear: damage
    public float spear_back = 2.5f; // spear: seconds until a thrown spear is back in his hands
    public float spin_speed = 2.6f; // spear: turns a second while it guards
    public float duel_rules = 1.0f; // skill: 1 = the sword is a game of timing: misses leave you open, combos need rhythm, everything costs breath, finishers slow time. 0 = the old way
    public float whiff_more = 0.14f; // skill: seconds longer a swing that hits nothing holds you
    public float combo_window = 0.24f; // skill: seconds after the blade lands in which the next click carries the combo on
    public float combo_early = 0.07f; // skill: seconds before it lands that still count. Any earlier, or two clicks, and the combo drops
    public float drop_more = 0.16f; // skill: seconds longer a dropped combo holds you
    public float chain_cancel = 0.12f; // skill: share of the recovery before a well timed next cut starts
    public float combo_most = 6.0f; // skill: hits in a combo before the other one is thrown clear
    public float melee = 1.0f; // combos: 1 = knockback grows with damage, people can be hit in the air, and a hit can be broken off into a jump, a dash or another weapon. 0 = as before
    public float cut_knock = 4.4f; // combos: how hard a sword cut throws someone who is fresh, metres per second
    public float combo_tire = 0.90f; // combos: every hit in a combo does this share of the damage the one before it would have
    public float knock_grow = 1.3f; // combos: how much further everything throws someone who is nearly down. 1.3 = 2.3 times as far
    public float knock_stun = 0.20f; // combos: seconds nobody can act after any hit
    public float knock_hold = 0.040f; // combos: seconds more for every metre per second he is thrown at
    public float knock_lift = 5.6f; // combos: thrown harder than this, he leaves the ground
    public float knock_tumble = 9.0f; // combos: thrown harder than this, he tumbles and lands on his back unless he catches himself
    public float knock_float = 15.0f; // combos: pull on someone being hit around in the air. Lower = he hangs there longer
    public float knock_bend = 18.0f; // combos: how far you can bend your own flight by leaning on the keys as you are hit, degrees
    public float knock_chase = 4.5f; // combos: from how far away the next blow carries you to him, metres
    public float combo_limit = 12.0f; // combos: hits before he is thrown clear
    public float cut_hurt = 34.0f; // skill: damage of the first cut of a combo to a swordsman
    public float combo_fade = 0.78f; // skill: each further cut does this share of the one before
    public float cut_stun = 0.34f; // skill: seconds a cut holds whoever it hits
    public float cut_push = 2.7f; // skill: how hard a cut pushes him
    public float finish_hurt = 54.0f; // skill: finisher (E): damage
    public float finish_more = 10.0f; // skill: finisher: extra damage for every hit in the combo before it
    public float finish_quick = 0.17f; // skill: finisher out of a combo: seconds before the blade moves. On its own it takes over_windup
    public float finish_knock = 7.5f; // skill: finisher: how hard it throws him
    public float finish_push = 1.7f; // skill: finisher: how much harder for every hit in the combo before it
    public float finish_lift = 6.5f; // skill: finisher: how high it throws him
    public float fling_steer = 11.0f; // skill: how well you can steer while you are flying from a finisher
    public float tech_window = 0.2f; // skill: seconds before you hit the ground in which Space, dash or guard lands you on your feet
    public float down_time = 0.9f; // skill: seconds on your back if you do not
    public float deadly_time = 1.1f; // skill: seconds you get when a finisher is about to land on you
    public float deadly_less = 0.1f; // skill: share of that you lose for every hit in the combo before it
    public float deadly_watch = 0.32f; // skill: the same when it is the enemy who has to answer yours
    public float deadly_lead = 0.12f; // skill: how far before the blow time slows down, in seconds of the fight
    public float dot_size = 0.1f; // skill: how close to the dot you have to click to parry. 1 = half the height of the screen
    public float dot_speed = 1.0f; // skill: mouse speed of the crosshair in that moment
    public float slip_time = 0.32f; // skill: seconds a dodge takes
    public float slip_speed = 6.5f; // skill: how fast you dodge, metres per second
    public float slip_open = 0.26f; // skill: seconds longer a finisher you dodged leaves him open
    public float break_time = 1.0f; // skill: seconds a broken guard leaves you open
    public float kill_moves = 1.0f; // skill: 1 = E on someone lying on his back stabs him through the heart, and a cut that takes the last of his health is a slice across the neck. 0 = plain knockouts
    public float stab_reach = 3.4f; // skill: heart stab: how near you have to be, metres. You leap the rest
    public float stab_windup = 0.42f; // skill: heart stab: seconds in the air before the blade comes down
    public float stab_hurt = 999.0f; // skill: heart stab: damage. 999 = always the end
    public float stab_recovery = 0.85f; // skill: heart stab: seconds until the blade is out again and you are ready
    public float stab_stuck = 0.25f; // skill: heart stab: seconds longer it is stuck in the ground if he rolls away
    public float enemy_stabs = 1.0f; // skill: how often the enemy comes after you when you are on your back. 0 = never, 1 = as his skill allows
    public float kill_time = 1.25f; // skill: neck slice: seconds from the blow to standing ready again
    public float kill_slow = 0.3f; // skill: neck slice: how fast time runs as the blade goes through. 1 = no slow motion
    public float kill_camera = 1.0f; // skill: how far the camera comes round to watch. 0 = it stays where it is
    public float blood = 1.0f; // skill: how much blood. 0 = none, 1 = a little, 2 = twice that
    public float strike_breath = 10.0f; // skill: breath a cut costs. The full bar is guard_max
    public float finish_breath = 20.0f; // skill: breath a finisher costs
    public float thrust_breath = 14.0f; // skill: breath a thrust costs
    public float dash_breath = 13.0f; // skill: breath a dash costs
    public float jump_breath = 14.0f; // skill: breath a jump costs
    public float smash_hurt = 56.0f; // skill: jump smash (jump, then the finisher): damage under the blade. The edge of it does half
    public float smash_high = 34.0f; // skill: jump smash: extra damage from ten metres up. Lower gives a share of it
    public float smash_reach = 2.8f; // skill: jump smash: how far from him the ground still hits, metres
    public float smash_windup = 0.2f; // skill: jump smash: seconds in the air with the sword over his head
    public float smash_hop = 4.0f; // skill: jump smash: the little lift at the start, metres per second
    public float smash_speed = 24.0f; // skill: jump smash: how fast he comes down, metres per second
    public float smash_leap = 6.0f; // skill: jump smash: from how far away he steers at the other one, metres
    public float smash_drive = 11.0f; // skill: jump smash: how fast he can fly at him, metres per second
    public float smash_knock = 7.0f; // skill: jump smash: how hard it throws him
    public float smash_lift = 8.0f; // skill: jump smash: how high it throws him
    public float smash_recovery = 0.55f; // skill: jump smash: seconds in the crouch afterwards. A miss takes longer
    public float smash_breath = 18.0f; // skill: jump smash: breath it costs, on top of the jump
    public float smash_block = 45.0f; // skill: jump smash: breath it costs to block one
    public float super_breath = 35.0f; // skill: breath a fully charged super jump costs. A shorter one costs less
    public float block_recoil = 0.36f; // skill: seconds a cut that bounced off a guard holds you
    public float block_breath = 25.0f; // skill: breath a cut on your guard costs
    public float slip_breath = 6.0f; // skill: breath a dodge costs
    public float feint_breath = 5.0f; // skill: breath a feint costs
    public float breath_hit = 4.0f; // skill: breath you win back with every hit
    public float parry_breath = 45.0f; // skill: breath you win back with a parry
    public float breath_wait = 0.45f; // skill: seconds of rest before breath comes back
    public float breath_back = 36.0f; // skill: breath that comes back per second
    public float winded_until = 30.0f; // skill: at zero you are out of breath: no cuts, dashes or jumps until this much is back
    public float dash_safe = 0.07f; // skill: seconds at the start of a dash in which nothing can hit you
    public float focus_time = 1.3f; // skill: seconds of calm in a standoff until your blade glints
    public float focus_power = 1.5f; // skill: how many times the damage the first cut after that does. 1 = no glint
    public float standoff_zoom = 8.0f; // skill: how much the view closes in during a standoff, degrees. 0 = off
    public float standoff_hush = 0.7f; // skill: how much the music fades in a standoff. 0 = off
    public float enemy_answers = 1.0f; // skill: how often the enemy parries or dodges your finishers. 0 = never, 1 = as his skill allows
    public float block_move = 0.45f; // share of run speed while blocking
    public float guard_max = 100.0f; // full guard
    public float guard_on_hit = 14.0f; // guard gained by landing a cut
    public float block_cost = 25.0f; // guard lost per blocked hit
    public float parry_window = 0.15f; // seconds after pressing block that count as a parry
    public float parry_refund = 30.0f; // guard gained by a parry
    public float bag_spring = 26.0f; // how fast it swings back
    public float bag_damp = 1.7f; // how fast it settles
    public float bag_warn = 0.5f; // seconds of warning before it swings at you
    public float bag_every = 1.6f; // seconds between its swings
    public float sound_volume = 0.8f; // loudness of every sound effect together. The music has its own numbers
    public float step_volume = 0.35f; // loudness of footsteps. 0 = off
    public float music_volume = 0.35f; // loudness of the practice music. 0 = off
    public float battle_volume = 0.3f; // loudness of the battle music. 0 = off
    public float swing_volume = 0.8f; // loudness of the sword swing. 0 = off
    public float swing_lead = 0.10f; // seconds the swing sound starts before the blade moves. Raise it if the sound feels late
    public float cam_distance = 4.0f; // metres behind you
    public float cam_match = 0.9f; // match: metres further back
    public float cam_height = 1.6f; // metres above your feet
    public float cam_shoulder = 0.7f; // metres to the side
    public float cam_follow = 14.0f; // higher = stuck to you, lower = floatier
    public float cam_shake = 1.0f; // shake and tilt on hits. 0 = off
    public float cam_dash_zoom = 9.0f; // how much the view widens on a dash. 0 = off
    public float cam_fov = 64.0f; // degrees
    public float split_screen = 1.0f; // two players: 1 = side by side, 2 = one above the other. The players screen (M) saves it here
    public float split_view = 10.0f; // two players side by side: degrees more to see, because half a screen is narrow
    public float lefty = 0.0f; // which hand is on the keys. 0 = left hand on WASD, 1 = right hand on the arrow keys, 2 = the same with the mouse buttons swapped. L switches while you play
    public float rumble = 1.0f; // how strongly the controller shakes. 0 = off
    public float pad_dot = 1.45f; // controller only: how much bigger the dot of a deadly moment counts, because a stick is slower than a mouse
    public float mouse_sens = 1.0f; // mouse look speed
    public float stick_sens = 220.0f; // stick look speed, degrees per second
    public float flick_degrees = 1.5f; // dot only: how far the dot must be moving to choose the side of a side cut

    public bool Set(string name, float value)
    {
        if (name == "aim_dot") { aim_dot = value; return true; }
        if (name == "cut_angle") { cut_angle = value; return true; }
        if (name == "cut_queue") { cut_queue = value; return true; }
        if (name == "draw_help") { draw_help = value; return true; }
        if (name == "draw_min") { draw_min = value; return true; }
        if (name == "swing_look") { swing_look = value; return true; }
        if (name == "run_speed") { run_speed = value; return true; }
        if (name == "accel") { accel = value; return true; }
        if (name == "decel") { decel = value; return true; }
        if (name == "air_accel") { air_accel = value; return true; }
        if (name == "turn_rate") { turn_rate = value; return true; }
        if (name == "jump_speed") { jump_speed = value; return true; }
        if (name == "gravity") { gravity = value; return true; }
        if (name == "fall_gravity") { fall_gravity = value; return true; }
        if (name == "short_hop") { short_hop = value; return true; }
        if (name == "coyote") { coyote = value; return true; }
        if (name == "dash_speed") { dash_speed = value; return true; }
        if (name == "dash_time") { dash_time = value; return true; }
        if (name == "dash_cooldown") { dash_cooldown = value; return true; }
        if (name == "dash_exit_speed") { dash_exit_speed = value; return true; }
        if (name == "input_buffer") { input_buffer = value; return true; }
        if (name == "super_charge") { super_charge = value; return true; }
        if (name == "super_height") { super_height = value; return true; }
        if (name == "super_least") { super_least = value; return true; }
        if (name == "super_gravity") { super_gravity = value; return true; }
        if (name == "super_hang") { super_hang = value; return true; }
        if (name == "super_speed") { super_speed = value; return true; }
        if (name == "super_glide") { super_glide = value; return true; }
        if (name == "super_slam") { super_slam = value; return true; }
        if (name == "mage_speed") { mage_speed = value; return true; }
        if (name == "fly") { fly = value; return true; }
        if (name == "mage_walk") { mage_walk = value; return true; }
        if (name == "fly_jump") { fly_jump = value; return true; }
        if (name == "fly_push") { fly_push = value; return true; }
        if (name == "fly_every") { fly_every = value; return true; }
        if (name == "fly_fall") { fly_fall = value; return true; }
        if (name == "fly_sink") { fly_sink = value; return true; }
        if (name == "fly_turn") { fly_turn = value; return true; }
        if (name == "fly_stop") { fly_stop = value; return true; }
        if (name == "fly_dive") { fly_dive = value; return true; }
        if (name == "fly_swoop") { fly_swoop = value; return true; }
        if (name == "fly_fast") { fly_fast = value; return true; }
        if (name == "fly_carry") { fly_carry = value; return true; }
        if (name == "fly_sit") { fly_sit = value; return true; }
        if (name == "fly_lean") { fly_lean = value; return true; }
        if (name == "fly_fov") { fly_fov = value; return true; }
        if (name == "mage_height") { mage_height = value; return true; }
        if (name == "star_damage") { star_damage = value; return true; }
        if (name == "star_radius") { star_radius = value; return true; }
        if (name == "star_every") { star_every = value; return true; }
        if (name == "stone_life") { stone_life = value; return true; }
        if (name == "stone_most") { stone_most = value; return true; }
        if (name == "stone_launch") { stone_launch = value; return true; }
        if (name == "stone_every") { stone_every = value; return true; }
        if (name == "spirit_life") { spirit_life = value; return true; }
        if (name == "spirit_damage") { spirit_damage = value; return true; }
        if (name == "spirit_every") { spirit_every = value; return true; }
        if (name == "bow_full") { bow_full = value; return true; }
        if (name == "bow_perfect") { bow_perfect = value; return true; }
        if (name == "bow_critical") { bow_critical = value; return true; }
        if (name == "bow_least") { bow_least = value; return true; }
        if (name == "bow_damage") { bow_damage = value; return true; }
        if (name == "bow_speed") { bow_speed = value; return true; }
        if (name == "bow_drop") { bow_drop = value; return true; }
        if (name == "bow_reload") { bow_reload = value; return true; }
        if (name == "bow_follow") { bow_follow = value; return true; }
        if (name == "bow_quick") { bow_quick = value; return true; }
        if (name == "bow_quick_every") { bow_quick_every = value; return true; }
        if (name == "bow_spread") { bow_spread = value; return true; }
        if (name == "bow_mage") { bow_mage = value; return true; }
        if (name == "bow_move") { bow_move = value; return true; }
        if (name == "bow_zoom") { bow_zoom = value; return true; }
        if (name == "bow_look") { bow_look = value; return true; }
        if (name == "column_strikes") { column_strikes = value; return true; }
        if (name == "column_back") { column_back = value; return true; }
        if (name == "stone_strikes") { stone_strikes = value; return true; }
        if (name == "ward_max") { ward_max = value; return true; }
        if (name == "ward_drain") { ward_drain = value; return true; }
        if (name == "ward_regen") { ward_regen = value; return true; }
        if (name == "ward_cost") { ward_cost = value; return true; }
        if (name == "ward_perfect") { ward_perfect = value; return true; }
        if (name == "mage_hits") { mage_hits = value; return true; }
        if (name == "mage_down") { mage_down = value; return true; }
        if (name == "foe_health") { foe_health = value; return true; }
        if (name == "foe_every") { foe_every = value; return true; }
        if (name == "foe_most") { foe_most = value; return true; }
        if (name == "foe_hunt") { foe_hunt = value; return true; }
        if (name == "stone_damage") { stone_damage = value; return true; }
        if (name == "guard_regen") { guard_regen = value; return true; }
        if (name == "guard_wear") { guard_wear = value; return true; }
        if (name == "fighter_health") { fighter_health = value; return true; }
        if (name == "mage_life") { mage_life = value; return true; }
        if (name == "rounds_to_win") { rounds_to_win = value; return true; }
        if (name == "round_wait") { round_wait = value; return true; }
        if (name == "enemy_skill") { enemy_skill = value; return true; }
        if (name == "enemy_tell") { enemy_tell = value; return true; }
        if (name == "enemy_spell_tell") { enemy_spell_tell = value; return true; }
        if (name == "mage_pace") { mage_pace = value; return true; }
        if (name == "foe_damage") { foe_damage = value; return true; }
        if (name == "partner_helps") { partner_helps = value; return true; }
        if (name == "partner_skill") { partner_skill = value; return true; }
        if (name == "stance_stop") { stance_stop = value; return true; }
        if (name == "retreat_step") { retreat_step = value; return true; }
        if (name == "retreat_most") { retreat_most = value; return true; }
        if (name == "sword") { sword = value; return true; }
        if (name == "enemy_sword") { enemy_sword = value; return true; }
        if (name == "sharpness") { sharpness = value; return true; }
        if (name == "smooth_fps") { smooth_fps = value; return true; }
        if (name == "rebound_time") { rebound_time = value; return true; }
        if (name == "rebound_heavy") { rebound_heavy = value; return true; }
        if (name == "rebound_guard") { rebound_guard = value; return true; }
        if (name == "rebound_push") { rebound_push = value; return true; }
        if (name == "parry_stagger") { parry_stagger = value; return true; }
        if (name == "hit_stop") { hit_stop = value; return true; }
        if (name == "hit_kick") { hit_kick = value; return true; }
        if (name == "hit_numbers") { hit_numbers = value; return true; }
        if (name == "hit_words") { hit_words = value; return true; }
        if (name == "step_length") { step_length = value; return true; }
        if (name == "strikes") { strikes = value; return true; }
        if (name == "strike_window") { strike_window = value; return true; }
        if (name == "strike_buffer") { strike_buffer = value; return true; }
        if (name == "third_windup") { third_windup = value; return true; }
        if (name == "third_active") { third_active = value; return true; }
        if (name == "third_recovery") { third_recovery = value; return true; }
        if (name == "third_cancel") { third_cancel = value; return true; }
        if (name == "third_lunge") { third_lunge = value; return true; }
        if (name == "third_reach") { third_reach = value; return true; }
        if (name == "third_arc") { third_arc = value; return true; }
        if (name == "third_damage") { third_damage = value; return true; }
        if (name == "card_every") { card_every = value; return true; }
        if (name == "chain_every") { chain_every = value; return true; }
        if (name == "chain_most") { chain_most = value; return true; }
        if (name == "mana_max") { mana_max = value; return true; }
        if (name == "mana_start") { mana_start = value; return true; }
        if (name == "mana_trickle") { mana_trickle = value; return true; }
        if (name == "dive_dots") { dive_dots = value; return true; }
        if (name == "dive_mana") { dive_mana = value; return true; }
        if (name == "dive_least") { dive_least = value; return true; }
        if (name == "dive_below") { dive_below = value; return true; }
        if (name == "dive_reach") { dive_reach = value; return true; }
        if (name == "dive_first") { dive_first = value; return true; }
        if (name == "dive_beat") { dive_beat = value; return true; }
        if (name == "dive_ring") { dive_ring = value; return true; }
        if (name == "dive_size") { dive_size = value; return true; }
        if (name == "dive_perfect") { dive_perfect = value; return true; }
        if (name == "dive_good") { dive_good = value; return true; }
        if (name == "dive_okay") { dive_okay = value; return true; }
        if (name == "dive_sens") { dive_sens = value; return true; }
        if (name == "star_mana") { star_mana = value; return true; }
        if (name == "lance_mana") { lance_mana = value; return true; }
        if (name == "comet_mana") { comet_mana = value; return true; }
        if (name == "pillar_mana") { pillar_mana = value; return true; }
        if (name == "pillar_more") { pillar_more = value; return true; }
        if (name == "wall_mana") { wall_mana = value; return true; }
        if (name == "sand_mana") { sand_mana = value; return true; }
        if (name == "sand_radius") { sand_radius = value; return true; }
        if (name == "sand_time") { sand_time = value; return true; }
        if (name == "sand_slow") { sand_slow = value; return true; }
        if (name == "sand_grab") { sand_grab = value; return true; }
        if (name == "gale_mana") { gale_mana = value; return true; }
        if (name == "gale_radius") { gale_radius = value; return true; }
        if (name == "gale_time") { gale_time = value; return true; }
        if (name == "gale_health") { gale_health = value; return true; }
        if (name == "quake_mana") { quake_mana = value; return true; }
        if (name == "boulder_mana") { boulder_mana = value; return true; }
        if (name == "swordman_mana") { swordman_mana = value; return true; }
        if (name == "bowman_mana") { bowman_mana = value; return true; }
        if (name == "bird_mana") { bird_mana = value; return true; }
        if (name == "lance_damage") { lance_damage = value; return true; }
        if (name == "lance_width") { lance_width = value; return true; }
        if (name == "comet_damage") { comet_damage = value; return true; }
        if (name == "comet_radius") { comet_radius = value; return true; }
        if (name == "comet_time") { comet_time = value; return true; }
        if (name == "pillar_most") { pillar_most = value; return true; }
        if (name == "pillar_sens") { pillar_sens = value; return true; }
        if (name == "quake_damage") { quake_damage = value; return true; }
        if (name == "quake_radius") { quake_radius = value; return true; }
        if (name == "boulder_damage") { boulder_damage = value; return true; }
        if (name == "boulder_time") { boulder_time = value; return true; }
        if (name == "boulder_speed") { boulder_speed = value; return true; }
        if (name == "boulder_turn") { boulder_turn = value; return true; }
        if (name == "swordman_health") { swordman_health = value; return true; }
        if (name == "bowman_health") { bowman_health = value; return true; }
        if (name == "bird_health") { bird_health = value; return true; }
        if (name == "swordman_damage") { swordman_damage = value; return true; }
        if (name == "bowman_damage") { bowman_damage = value; return true; }
        if (name == "bird_damage") { bird_damage = value; return true; }
        if (name == "bowman_every") { bowman_every = value; return true; }
        if (name == "bolt_speed") { bolt_speed = value; return true; }
        if (name == "minion_speed") { minion_speed = value; return true; }
        if (name == "minion_turn") { minion_turn = value; return true; }
        if (name == "mark_mana") { mark_mana = value; return true; }
        if (name == "mark_every") { mark_every = value; return true; }
        if (name == "mark_sight") { mark_sight = value; return true; }
        if (name == "trap_mana") { trap_mana = value; return true; }
        if (name == "third_knock") { third_knock = value; return true; }
        if (name == "third_freeze") { third_freeze = value; return true; }
        if (name == "sound_volume") { sound_volume = value; return true; }
        if (name == "step_volume") { step_volume = value; return true; }
        if (name == "side_windup") { side_windup = value; return true; }
        if (name == "side_active") { side_active = value; return true; }
        if (name == "side_recovery") { side_recovery = value; return true; }
        if (name == "side_cancel") { side_cancel = value; return true; }
        if (name == "side_lunge") { side_lunge = value; return true; }
        if (name == "side_reach") { side_reach = value; return true; }
        if (name == "side_arc") { side_arc = value; return true; }
        if (name == "side_damage") { side_damage = value; return true; }
        if (name == "side_knock") { side_knock = value; return true; }
        if (name == "side_freeze") { side_freeze = value; return true; }
        if (name == "over_windup") { over_windup = value; return true; }
        if (name == "over_active") { over_active = value; return true; }
        if (name == "over_recovery") { over_recovery = value; return true; }
        if (name == "over_cancel") { over_cancel = value; return true; }
        if (name == "over_lunge") { over_lunge = value; return true; }
        if (name == "over_reach") { over_reach = value; return true; }
        if (name == "over_arc") { over_arc = value; return true; }
        if (name == "over_damage") { over_damage = value; return true; }
        if (name == "over_knock") { over_knock = value; return true; }
        if (name == "over_freeze") { over_freeze = value; return true; }
        if (name == "thrust_windup") { thrust_windup = value; return true; }
        if (name == "thrust_active") { thrust_active = value; return true; }
        if (name == "thrust_recovery") { thrust_recovery = value; return true; }
        if (name == "thrust_cancel") { thrust_cancel = value; return true; }
        if (name == "thrust_lunge") { thrust_lunge = value; return true; }
        if (name == "thrust_reach") { thrust_reach = value; return true; }
        if (name == "thrust_arc") { thrust_arc = value; return true; }
        if (name == "thrust_damage") { thrust_damage = value; return true; }
        if (name == "thrust_knock") { thrust_knock = value; return true; }
        if (name == "thrust_freeze") { thrust_freeze = value; return true; }
        if (name == "attack_move") { attack_move = value; return true; }
        if (name == "aim_range") { aim_range = value; return true; }
        if (name == "aim_angle") { aim_angle = value; return true; }
        if (name == "jab_windup") { jab_windup = value; return true; }
        if (name == "jab_active") { jab_active = value; return true; }
        if (name == "jab_recovery") { jab_recovery = value; return true; }
        if (name == "jab_cancel") { jab_cancel = value; return true; }
        if (name == "jab_lunge") { jab_lunge = value; return true; }
        if (name == "jab_reach") { jab_reach = value; return true; }
        if (name == "jab_damage") { jab_damage = value; return true; }
        if (name == "jab_knock") { jab_knock = value; return true; }
        if (name == "longjab_windup") { longjab_windup = value; return true; }
        if (name == "longjab_active") { longjab_active = value; return true; }
        if (name == "longjab_recovery") { longjab_recovery = value; return true; }
        if (name == "longjab_cancel") { longjab_cancel = value; return true; }
        if (name == "longjab_lunge") { longjab_lunge = value; return true; }
        if (name == "longjab_reach") { longjab_reach = value; return true; }
        if (name == "longjab_damage") { longjab_damage = value; return true; }
        if (name == "longjab_knock") { longjab_knock = value; return true; }
        if (name == "sweep_windup") { sweep_windup = value; return true; }
        if (name == "sweep_active") { sweep_active = value; return true; }
        if (name == "sweep_recovery") { sweep_recovery = value; return true; }
        if (name == "sweep_cancel") { sweep_cancel = value; return true; }
        if (name == "sweep_lunge") { sweep_lunge = value; return true; }
        if (name == "sweep_reach") { sweep_reach = value; return true; }
        if (name == "sweep_damage") { sweep_damage = value; return true; }
        if (name == "sweep_knock") { sweep_knock = value; return true; }
        if (name == "sweep_down") { sweep_down = value; return true; }
        if (name == "throw_windup") { throw_windup = value; return true; }
        if (name == "throw_damage") { throw_damage = value; return true; }
        if (name == "spear_back") { spear_back = value; return true; }
        if (name == "spin_speed") { spin_speed = value; return true; }
        if (name == "duel_rules") { duel_rules = value; return true; }
        if (name == "whiff_more") { whiff_more = value; return true; }
        if (name == "combo_window") { combo_window = value; return true; }
        if (name == "combo_early") { combo_early = value; return true; }
        if (name == "drop_more") { drop_more = value; return true; }
        if (name == "chain_cancel") { chain_cancel = value; return true; }
        if (name == "combo_most") { combo_most = value; return true; }
        if (name == "melee") { melee = value; return true; }
        if (name == "cut_knock") { cut_knock = value; return true; }
        if (name == "combo_tire") { combo_tire = value; return true; }
        if (name == "knock_grow") { knock_grow = value; return true; }
        if (name == "knock_stun") { knock_stun = value; return true; }
        if (name == "knock_hold") { knock_hold = value; return true; }
        if (name == "knock_lift") { knock_lift = value; return true; }
        if (name == "knock_tumble") { knock_tumble = value; return true; }
        if (name == "knock_float") { knock_float = value; return true; }
        if (name == "knock_bend") { knock_bend = value; return true; }
        if (name == "knock_chase") { knock_chase = value; return true; }
        if (name == "combo_limit") { combo_limit = value; return true; }
        if (name == "cut_hurt") { cut_hurt = value; return true; }
        if (name == "combo_fade") { combo_fade = value; return true; }
        if (name == "cut_stun") { cut_stun = value; return true; }
        if (name == "cut_push") { cut_push = value; return true; }
        if (name == "finish_hurt") { finish_hurt = value; return true; }
        if (name == "finish_more") { finish_more = value; return true; }
        if (name == "finish_quick") { finish_quick = value; return true; }
        if (name == "finish_knock") { finish_knock = value; return true; }
        if (name == "finish_push") { finish_push = value; return true; }
        if (name == "finish_lift") { finish_lift = value; return true; }
        if (name == "fling_steer") { fling_steer = value; return true; }
        if (name == "tech_window") { tech_window = value; return true; }
        if (name == "down_time") { down_time = value; return true; }
        if (name == "deadly_time") { deadly_time = value; return true; }
        if (name == "deadly_less") { deadly_less = value; return true; }
        if (name == "deadly_watch") { deadly_watch = value; return true; }
        if (name == "deadly_lead") { deadly_lead = value; return true; }
        if (name == "dot_size") { dot_size = value; return true; }
        if (name == "dot_speed") { dot_speed = value; return true; }
        if (name == "slip_time") { slip_time = value; return true; }
        if (name == "slip_speed") { slip_speed = value; return true; }
        if (name == "slip_open") { slip_open = value; return true; }
        if (name == "break_time") { break_time = value; return true; }
        if (name == "kill_moves") { kill_moves = value; return true; }
        if (name == "stab_reach") { stab_reach = value; return true; }
        if (name == "stab_windup") { stab_windup = value; return true; }
        if (name == "stab_hurt") { stab_hurt = value; return true; }
        if (name == "stab_recovery") { stab_recovery = value; return true; }
        if (name == "stab_stuck") { stab_stuck = value; return true; }
        if (name == "enemy_stabs") { enemy_stabs = value; return true; }
        if (name == "kill_time") { kill_time = value; return true; }
        if (name == "kill_slow") { kill_slow = value; return true; }
        if (name == "kill_camera") { kill_camera = value; return true; }
        if (name == "blood") { blood = value; return true; }
        if (name == "strike_breath") { strike_breath = value; return true; }
        if (name == "finish_breath") { finish_breath = value; return true; }
        if (name == "thrust_breath") { thrust_breath = value; return true; }
        if (name == "dash_breath") { dash_breath = value; return true; }
        if (name == "jump_breath") { jump_breath = value; return true; }
        if (name == "smash_hurt") { smash_hurt = value; return true; }
        if (name == "smash_high") { smash_high = value; return true; }
        if (name == "smash_reach") { smash_reach = value; return true; }
        if (name == "smash_windup") { smash_windup = value; return true; }
        if (name == "smash_hop") { smash_hop = value; return true; }
        if (name == "smash_speed") { smash_speed = value; return true; }
        if (name == "smash_leap") { smash_leap = value; return true; }
        if (name == "smash_drive") { smash_drive = value; return true; }
        if (name == "smash_knock") { smash_knock = value; return true; }
        if (name == "smash_lift") { smash_lift = value; return true; }
        if (name == "smash_recovery") { smash_recovery = value; return true; }
        if (name == "smash_breath") { smash_breath = value; return true; }
        if (name == "smash_block") { smash_block = value; return true; }
        if (name == "super_breath") { super_breath = value; return true; }
        if (name == "block_recoil") { block_recoil = value; return true; }
        if (name == "block_breath") { block_breath = value; return true; }
        if (name == "slip_breath") { slip_breath = value; return true; }
        if (name == "feint_breath") { feint_breath = value; return true; }
        if (name == "breath_hit") { breath_hit = value; return true; }
        if (name == "parry_breath") { parry_breath = value; return true; }
        if (name == "breath_wait") { breath_wait = value; return true; }
        if (name == "breath_back") { breath_back = value; return true; }
        if (name == "winded_until") { winded_until = value; return true; }
        if (name == "dash_safe") { dash_safe = value; return true; }
        if (name == "focus_time") { focus_time = value; return true; }
        if (name == "focus_power") { focus_power = value; return true; }
        if (name == "standoff_zoom") { standoff_zoom = value; return true; }
        if (name == "standoff_hush") { standoff_hush = value; return true; }
        if (name == "enemy_answers") { enemy_answers = value; return true; }
        if (name == "block_move") { block_move = value; return true; }
        if (name == "guard_max") { guard_max = value; return true; }
        if (name == "guard_on_hit") { guard_on_hit = value; return true; }
        if (name == "block_cost") { block_cost = value; return true; }
        if (name == "parry_window") { parry_window = value; return true; }
        if (name == "parry_refund") { parry_refund = value; return true; }
        if (name == "bag_spring") { bag_spring = value; return true; }
        if (name == "bag_damp") { bag_damp = value; return true; }
        if (name == "bag_warn") { bag_warn = value; return true; }
        if (name == "bag_every") { bag_every = value; return true; }
        if (name == "battle_volume") { battle_volume = value; return true; }
        if (name == "music_volume") { music_volume = value; return true; }
        if (name == "swing_volume") { swing_volume = value; return true; }
        if (name == "swing_lead") { swing_lead = value; return true; }
        if (name == "cam_distance") { cam_distance = value; return true; }
        if (name == "cam_match") { cam_match = value; return true; }
        if (name == "cam_height") { cam_height = value; return true; }
        if (name == "cam_shoulder") { cam_shoulder = value; return true; }
        if (name == "cam_follow") { cam_follow = value; return true; }
        if (name == "cam_shake") { cam_shake = value; return true; }
        if (name == "cam_dash_zoom") { cam_dash_zoom = value; return true; }
        if (name == "cam_fov") { cam_fov = value; return true; }
        if (name == "split_screen") { split_screen = value; return true; }
        if (name == "split_view") { split_view = value; return true; }
        if (name == "lefty") { lefty = value; return true; }
        if (name == "rumble") { rumble = value; return true; }
        if (name == "pad_dot") { pad_dot = value; return true; }
        if (name == "mouse_sens") { mouse_sens = value; return true; }
        if (name == "stick_sens") { stick_sens = value; return true; }
        if (name == "flick_degrees") { flick_degrees = value; return true; }
        return false;
    }

    public const int MOVE = 0; public const int CUT = 1; public const int DASH = 2; public const int STUN = 3;
    public const int TO_RIGHT = 1; public const int TO_LEFT = 2; public const int OVERHEAD = 3; public const int THRUST = 4;
    public const int STRIKE1 = 5; public const int STRIKE2 = 6; public const int STRIKE3 = 7; // the left-click combo
    public const int EV_SWING = 1; public const int EV_HEAVY = 2; public const int EV_HIT = 4; public const int EV_BIGHIT = 8;
    public const int EV_PARRY = 16; public const int EV_BLOCK = 32; public const int EV_DASH = 64; public const int EV_JUMP = 128;
    public const int EV_LAND = 256; public const int EV_HURT = 512; public const int EV_BREAK = 1024; public const int EV_STEP = 2048;
    public const int EV_LAUNCH = 4096; public const int EV_SLAM = 8192; public const int EV_CAST = 16384; public const int EV_BLAST = 32768; public const int EV_RISE = 65536; public const int EV_SPIRIT = 131072; public const int EV_BONK = 262144; public const int EV_SWAP = 524288; public const int EV_PAGE = 1048576;
    public const int EV_CUTSTONE = 1 << 21; public const int EV_FOE = 1 << 22; public const int EV_FOEHIT = 1 << 23; public const int EV_FOEDOWN = 1 << 24; public const int EV_WARD = 1 << 25; public const int EV_WARDHIT = 1 << 26; public const int EV_REFLECT = 1 << 27; public const int EV_MAGEHIT = 1 << 28; public const int EV_FALL = 1 << 29; public const int EV_KO = 1 << 30; public const int EV_STARHIT = int.MinValue;
    public const float TICK = 1.0f / 120.0f;
    public const float BODY_R = 0.4f; public const float BAG_R = 0.38f; public const float ARENA_R = 22.0f;
    public const int PILLARS = 8; public const float PILLAR_R = 0.7f; public const float PILLAR_RING = 16.5f;

    // Swordsman
    public float x = 0.0f; public float y = 0.0f; public float z = -5.0f;
    public float vx = 0.0f; public float vy = 0.0f; public float vz = 0.0f;
    public float yaw = 0.0f; public int state = 0; public float t = 0.0f; public int cut = 0; public bool cutHit = false; public bool swung = true;
    public bool blocking = false; public float blockT = 0.0f; public float guard = 100.0f; public float stunFor = 0.0f;
    public float freeze = 0.0f; public float airT = 0.0f; public bool airDash = false; public float dashCd = 0.0f;
    public float dashX = 0.0f; public float dashZ = 0.0f; public float faceTo = 0.0f; public int lastSide = 2;
    public int combo = 0; public float comboT = 0.0f; public float totalDamage = 0.0f; public float landT = 1.0f;
    public float bufCut = 0.0f; public int bufCutKind = 0; public float bufDash = 0.0f; public float bufJump = 0.0f;
    public bool jumping = false; public bool blockWas = false;
    public Pose pose = new Pose(); public Pose prevPose = new Pose();
    public float prevX = 0.0f; public float prevY = 0.0f; public float prevZ = -5.0f; public float prevYaw = 0.0f;

    // Super jump: hold guard, hold jump to charge, let go to launch
    public float charge = 0.0f; public bool charging = false; public bool super = false; public float slam = 0.0f; public float slamT = 9.0f; bool jumpWas = false; float tilt = 0.0f; float settled = 0.0f; float camBack = 4.0f; // camera distance right now; shorter when something is in the way

    // Sandbag
    public float bagX = 0.0f; public float bagZ = 0.0f; public float bagVX = 0.0f; public float bagVZ = 0.0f;
    public float prevBagX = 0.0f; public float prevBagZ = 0.0f; public float bagSquash = 0.0f;
    public bool bagFights = false; public int bagState = 0; public float bagT = 0.0f;
    public float bagDirX = 0.0f; public float bagDirZ = 0.0f; public float bagFromX = 0.0f; public float bagFromZ = 0.0f;
    public float bagToX = 0.0f; public float bagToZ = 0.0f;

    // Camera
    public float camYaw = 0.0f; public float camPitch = 14.0f; public float camX = 0.0f; public float camY = 0.0f; public float camZ = -5.0f;
    public float shake = 0.0f; public float shakeT = 0.0f; public float fovKick = 0.0f; public float flickX = 0.0f; public float flickY = 0.0f;
    public float eyeX = 0.0f; public float eyeY = 3.0f; public float eyeZ = -10.0f; public float eyeRoll = 0.0f; public float fov = 68.0f;

    // Aim: the dot in the middle of the screen
    public float aimX = 0.0f; public float aimY = 1.2f; public float aimZ = 0.0f;   // the spot under the dot
    public float aimYaw = 0.0f; public float aimPitch = 0.0f;                        // from the swordsman to that spot
    public bool aimOnBag = false; public bool aimInReach = false; public float cutPitch = 0.0f;

    // Angled cuts: the angle the blade travels on screen. 0 = right, 90 = up, 180 = left, -90 = down
    public float cutAngle = 0.0f; public float cutRoll = 0.0f; public float bufAngle = 0.0f; public float bufFlick = 0.0f; public float pressAge = 9.0f;

    // Guard stance: the dot, and cuts at any angle, only exist while it is on
    public bool dotLive = false;      // the dot is showing right now
    public bool bufDot = false;       // the waiting press was made with the dot on
    public bool dotCut = false;       // the current cut was started with the dot on
    public bool swipeLock = false; public float offBag = 9.0f; public float bagPitch = 0.0f; // a swipe may drag the dot off the target; the target stays

    // Drawn cuts: hold the button to draw a line with the dot, let go to queue a cut along it.
    // Screen positions run from the middle of the screen; 1 = half the screen height.
    public const int QUEUE = 8;
    public float dotX = 0.0f; public float dotY = 0.0f;                       // where the dot is
    public bool drawing = false; public float drawX = 0.0f; public float drawY = 0.0f; public bool lineOnBag = false; // the line being drawn
    public int queued = 0;                                                    // cuts waiting; slot 0 goes next
    public int[] qKind = new int[QUEUE]; public float[] qAngle = new float[QUEUE]; public bool[] qBag = new bool[QUEUE]; public float[] qPitch = new float[QUEUE];
    public float[] qAimX = new float[QUEUE]; public float[] qAimY = new float[QUEUE]; public float[] qAimZ = new float[QUEUE];
    public float[] qX0 = new float[QUEUE]; public float[] qY0 = new float[QUEUE]; public float[] qX1 = new float[QUEUE]; public float[] qY1 = new float[QUEUE];
    public bool drawn = false; public bool tgtBag = false; public float tgtPitch = 0.0f; public float tgtX = 0.0f; public float tgtY = 0.0f; public float tgtZ = 0.0f; // the queued cut now playing
    public float castX = 0.0f; public float castY = 0.0f; public float castZ = 0.0f; public bool castBag = false;

    // Clock
    public float bank = 0.0f; public float alpha = 1.0f; public int events = 0; public int ticks = 0;
    public Controls held = new Controls();

    public void Start()
    {
        guard = guard_max; fov = cam_fov; StartMotion(); Camera(0.0f); Aim(); BuildFigure(0.0f);
    }

    // Call once per drawn frame. Runs the rules in fixed steps, whatever the frame rate.
    public void Frame(Controls c, float dt)
    {
        if (dt > 0.1f) { dt = 0.1f; }
        if (c.swap) { SwapTo(!mageMode); }
        if (Fighting() && matchOver && phaseT > 1.5f && (c.light || c.jump)) { NewRound(); c.light = false; c.jump = false; }
        if (c.foes && Testing()) { WearLab(); }
        if (c.foes && !Fighting()) { foesOn = !foesOn; foeT = foe_every; if (!foesOn) { for (int i = 0; i < foes.Length; i++) { foes[i].on = false; } } }
        Hear(c, c, dt);
        tempo = Pace(dt); bank = bank + dt * tempo;
        while (bank >= TICK)
        {
            if (Fighting()) { StepTeams(held, mageHeld); } else { Step(held); StepMage(mageHeld, TICK); } Spent();
            bank = bank - TICK;
        }
        alpha = bank / TICK; if (Fighting()) { rival.alpha = alpha; rival.BuildFigure(dt); if (rival.shake > 0.0f) { AddShake(rival.shake * 0.35f); rival.shake = 0.0f; } }
        See(dt);
    }

    // What the player's hands do to the camera, and which presses wait for the next step. m = the controls of whoever plays the mage
    void Hear(Controls c, Controls m, float dt)
    {
        float keyWasX = c.moveX; float keyWasY = c.moveY; if (doomer != null && !robot && !mageMode) { DoomInput(ref c, dt); } wasX = keyWasX; wasY = keyWasY; if (rival != null && rival.doomer != null && rival.robot) { rival.doomAge = rival.doomAge + dt; }
        mageHeld = MageInput(m, dt); if (mageMode) { c = new Controls(); } // whoever you are not playing stands still
        bool draw = cut_angle > 1.5f && DotWanted(c);
        if (!draw) { drawing = false; }
        if (draw && c.light) { drawing = true; drawX = dotX; drawY = dotY; }
        float turn = 1.0f; if (dotCut && !drawn && cut_angle > 0.5f && state == CUT) { turn = swing_look; } // mid-swing the mouse is a sword, not a head
        turn = turn * (1.0f - (1.0f - bow_look) * aimIn);
        if (drawing)
        {
            // The camera holds still while you draw; only the dot moves.
            turn = 0.0f; float unit = 0.017453293f / TanHalf();
            dotX = Clamp(dotX + c.lookX * unit, -1.4f, 1.4f); dotY = Clamp(dotY + c.lookY * unit, -0.92f, 0.92f);
        }
        else if (doomer == null || robot) { float home = M.Exp(-dt / 0.09f); dotX = dotX * home; dotY = dotY * home; }
        camYaw = Wrap(camYaw + c.lookX * turn);
        camPitch = Clamp(camPitch - c.lookY * turn, -78.0f, 65.0f);
        float keep = M.Exp(-dt / 0.07f);
        flickX = flickX * keep; flickY = flickY * keep;
        if (dotLive || c.mouseLook) { flickX = flickX + c.lookX; flickY = flickY + c.lookY; }
        Aim(); BowAim();
        if (drawing)
        {
            lineOnBag = FindOnLine(drawX, drawY, dotX, dotY);
            if (!c.lightHeld) { drawing = false; QueueLine(c); }
        }
        if (draw && c.heavy) { QueueCut(OVERHEAD, 0.0f, dotX, dotY, dotX, dotY); }
        if (draw && c.thrust) { QueueCut(THRUST, 0.0f, dotX, dotY, dotX, dotY); }
        if (draw) { c.light = false; c.heavy = false; c.thrust = false; } // these went to the queue
        // A press waits here until a step picks it up, so none are lost between frames.
        held.moveX = c.moveX; held.moveY = c.moveY; held.block = c.block; held.jumpHeld = c.jumpHeld; held.lightHeld = c.lightHeld; held.thrustHeld = c.thrustHeld; if (c.weapon > 0) { held.weapon = c.weapon; }
        held.light = held.light || c.light; held.heavy = held.heavy || c.heavy; held.thrust = held.thrust || c.thrust;
        held.dash = held.dash || c.dash; held.jump = held.jump || c.jump;
    }

    // The steps have used these presses up
    void Spent()
    {
        mageHeld.light = false; mageHeld.jump = false; mageHeld.spell = 0; mageHeld.heavy = false; mageHeld.thrust = false; mageHeld.card = 0; mageHeld.cardStep = 0; mageHeld.cardOn = 0; mageHeld.chain = false; mageHeld.chainPage = 0; mageHeld.chainCard = 0; mageHeld.unchain = false;
        held.light = false; held.heavy = false; held.thrust = false; held.dash = false; held.jump = false; held.weapon = 0;
    }

    // Moves the camera to where this frame is seen from
    void See(float dt)
    {
        Camera(dt);
        Aim(); BowAim();
        MageCamera(dt);
        BuildFigure(dt);
    }

    public int TakeEvents() { int e = events; events = 0; return e; }

    public void Step(Controls c)
    {
        float dt = TICK;
        ticks = ticks + 1; if (fallen) { c = new Controls(); bufCut = 0.0f; bufDash = 0.0f; bufJump = 0.0f; }
        prevX = x; prevY = y; prevZ = z; prevYaw = yaw; prevPose = pose; prevBagX = bagX; prevBagZ = bagZ;

        BowPresses(ref c); SpearPresses(ref c); DuelPresses(ref c); dotLive = DotWanted(c);
        offBag = offBag + dt; if (dotLive && aimOnBag) { offBag = 0.0f; bagPitch = aimPitch; }

        // Presses are remembered briefly, even while everything is frozen on a hit.
        if (c.light || c.heavy || c.thrust) { bufDot = dotLive; }
        if (c.light) { bufCut = input_buffer; if (InStrike() && !Skilled()) { bufCut = M.Max(input_buffer, strike_buffer); } bufCutKind = PickSide(c); pressAge = 0.0f; bufFlick = 0.0f; ReadAngle(); }
        if (c.heavy) { bufCut = input_buffer; bufCutKind = OVERHEAD; }
        if (c.thrust) { bufCut = input_buffer; bufCutKind = THRUST; }
        // A swipe that starts just after the click still counts
        pressAge = pressAge + dt;
        if (bufDot && cut_angle > 0.5f && cut_angle < 1.5f && pressAge < 0.05f)
        {
            ReadAngle();
            if (bufFlick > 0.0f && bufCut > 0.0f && IsSide(bufCutKind)) { bufCutKind = SideOf(bufAngle); }
            else if (bufFlick > 0.0f && state == CUT && t < pressAge + dt * 1.5f && IsSide(cut)) { SetAngle(bufAngle); }
        }
        if (c.dash) { bufDash = input_buffer; }
        if (c.jump) { bufJump = input_buffer; }

        float slack = 0.0f; if (drawn) { slack = 0.001f; } // do not lose a step to rounding between queued cuts
        if (freeze > slack) { freeze = freeze - dt; return; }

        // Stick to world direction
        float cr = Rad(camYaw);
        float mag = M.Sqrt(c.moveX * c.moveX + c.moveY * c.moveY);
        float sx = c.moveX; float sy = c.moveY;
        if (mag > 1.0f) { sx = sx / mag; sy = sy / mag; mag = 1.0f; }
        // Pushing forward: step in. Pulling back: step back. Neither: stand. The computer always steps in.
        stance = robot || sy > 0.3f ? ATTACK : sy < -0.3f ? RETREAT : NEUTRAL;
        float wx = sx * M.Cos(cr) + sy * M.Sin(cr);
        float wz = -sx * M.Sin(cr) + sy * M.Cos(cr); StepReel(wx, wz, mag, dt); StepMire(dt);

        t = t + dt; dashCd = dashCd - dt; safeT = safeT - dt; lockT = lockT - dt; stopT = stopT + dt; hurtT = hurtT + dt; if (Rules()) { Breathe(dt); } else if (Fighting() && !blocking && state != STUN) { guard = M.Min(guard_max, guard + guard_regen * dt); } StepSkill(dt); if (fallen) { fallT = fallT + dt; StepFall(); } if (getUp > 0.0f) { getUp = getUp - dt; }
        // How far past the earliest moment for the next cut this step landed. A queued cut starts with that time already on its clock.
        float over = 0.0f;
        if (state == CUT && drawn && Recovered()) { over = t - Windup(cut) - Active(cut) - Recovery(cut) * CancelAt(cut); if (over > dt) { over = 0.0f; } } landT = landT + dt; slamT = slamT + dt;
        if (InStrike()) { strikeAge = 0.0f; } else { strikeAge = strikeAge + dt; } if (state == STUN || state == DASH) { strike = 0; }
        comboT = comboT + dt; if (comboT > 1.4f) { combo = 0; }
        bool ground = Grounded();
        if (ground) { airT = 0.0f; airDash = false; jumping = false; } else { airT = airT + dt; }

        BowStep(c, dt); SpearStep(c, dt); bool bowGuard = weapon == BOW && c.block && ground && state == MOVE && !pulling && snapT <= 0.0f; // the super jump works from aiming too

        // Blocking
        bool canGuard = ground && (state == MOVE || (state == CUT && Recovered()) || (state == REBOUND && t > stunFor * rebound_guard));
        if (c.block && canGuard && weapon != BOW && !cocking)
        {
            if (state != MOVE) { Enter(MOVE); }
            if (!blockWas) { blockT = 0.0f; }
            blocking = true; blockWas = true; blockT = blockT + dt;
        }
        else { blocking = false; if (!c.block) { blockWas = false; } }

        // Charging the super jump
        bool letGo = charging && (!c.jumpHeld || !c.block) && ground && state == MOVE; // letting go of either button launches
        if (!letGo && (blocking || bowGuard) && c.jumpHeld && (charging || !jumpWas || c.jump)) { charging = true; charge = M.Min(1.0f, charge + dt / super_charge); bufJump = 0.0f; }
        else if (letGo) { Launch(); ground = false; }
        else { charging = false; charge = 0.0f; }
        jumpWas = c.jumpHeld;

        // What can start right now
        bool dashReady = dashCd <= 0.0f && (ground || !airDash) && state != STUN && state != DASH && state != KO && state != REBOUND && state != SLIP && state != KILL;
        bool broken = HitCancel(); if (Skilled() && state == CUT && !Free()) { dashReady = false; }
        if (state == CUT && t < Windup(cut) + Active(cut)) { dashReady = false; } if (broken && dashCd <= 0.0f && (ground || !airDash)) { dashReady = true; }
        bool cutReady = state == MOVE || (state == CUT && Recovered()) || (state == DASH && t > dash_time * (Rules() ? 0.35f : 0.6f)) || (state == SLIP && t > (slipWay == BEAT ? 0.10f : slip_time * 0.45f)); if (lockT > 0.0f) { cutReady = false; }
        bool jumpReady = airT <= coyote && !jumping && (state == MOVE || (state == CUT && Recovered()) || state == DASH || broken);

        if (bufDash > 0.0f && dashReady)
        {
            bufDash = 0.0f; blocking = false;
            if (mag > 0.2f) { dashX = wx / mag; dashZ = wz / mag; } else { float on = BowUp() ? yaw + bowTurn : yaw; dashX = M.Sin(Rad(on)); dashZ = M.Cos(Rad(on)); }
            if (!ground) { airDash = true; }
            ClearQueue(); TearLoose(); Enter(DASH); vy = 0.0f; events = events | EV_DASH; Spend(dash_breath);
        }
        else if (bufJump > 0.0f && jumpReady)
        {
            bufJump = 0.0f; blocking = false; jumping = true;
            ClearQueue(); Enter(MOVE); vy = jump_speed * TearLoose(); airT = coyote + 1.0f; events = events | EV_JUMP; ground = false; Spend(jump_breath); LeapAfter();
        }
        else if (link > 0 && state == CUT && Skilled() && Free())
        {
            blocking = false; drawn = false; bufCut = 0.0f; StartCut(link == 1 ? 0 : link == 2 ? OVERHEAD : THRUST, wx, wz, mag, true);
        }
        else if (queued > 0 && cutReady)
        {
            blocking = false; StartQueued(); t = over;
        }
        else if (bufCut > 0.0f && cutReady)
        {
            bufCut = 0.0f; blocking = false; drawn = false; StartCut(bufCutKind, wx, wz, mag);
        }
        bufCut = bufCut - dt; bufDash = bufDash - dt; bufJump = bufJump - dt;

        // Movement
        float tx = 0.0f; float tz = 0.0f; float rate = decel;
        if (state == MOVE)
        {
            float top = run_speed * Wading(); if (blocking) { top = top * block_move; } if (aiming && ground) { top = top * bow_move; } if (charging) { top = top * 0.35f; } if (super) { top = super_speed; }
            tx = wx * top; tz = wz * top;
            if (mag > 0.05f) { rate = accel; }
            if (!ground) { rate = air_accel; if (mag < 0.05f) { rate = air_accel * 0.25f; } }
            if (cocking) { yaw = TurnTo(yaw, SpearYaw(), turn_rate * dt); }
            else if (BowUp()) { yaw = TurnTo(yaw, BowYaw() - bowTurn, turn_rate * dt); }
            else if (blocking) { yaw = TurnTo(yaw, GuardYaw(), turn_rate * dt); }
            else if (mag > 0.1f) { yaw = TurnTo(yaw, Deg(M.Atan2(wx, wz)), turn_rate * dt); }
        }
        else if (state == CUT && stabbing) { StepStab(dt); tx = vx; tz = vz; rate = 0.0f; }
        else if (state == CUT && smashing) { StepSmash(dt); tx = vx; tz = vz; rate = 0.0f; }
        else if (state == KILL) { StepKill(dt); tx = vx; tz = vz; rate = 0.0f; }
        else if (state == CUT)
        {
            // Follow the dot early in the wind-up, then commit. The lunge moves the camera, which would drag the dot off your target.
            if (dotCut && t < Windup(cut) * 0.45f) { AimCut(); }
            float fx = M.Sin(Rad(faceTo)); float fz = M.Cos(Rad(faceTo));
            tx = wx * run_speed * attack_move * Wading(); tz = wz * run_speed * attack_move * Wading();
            bool driving = t > Windup(cut) * 0.45f && t < Windup(cut) + Active(cut);
            if (footing != ATTACK && ground)
            {
                // Neutral: he stands his ground. Retreat: the step goes the other way. Either way the cut decides, not the movement keys.
                tx = 0.0f; tz = 0.0f; rate = stance_stop; if (footing == RETREAT && (driving || (t < Windup(cut) && vx * fx + vz * fz < -0.5f))) { float back = M.Min(retreat_most, Lunge(cut) * retreat_step); tx = -fx * back; tz = -fz * back; rate = M.Max(rate, accel * 2.5f); }
            }
            else if (footing == ATTACK && driving && !BagInFace(weapon == SPEAR ? 2.3f : 1.45f)) { tx = tx + fx * Lunge(cut) * Wading(); tz = tz + fz * Lunge(cut) * Wading(); rate = accel * 2.5f; }
            else if (!driving && t < Windup(cut)) { rate = decel * 0.4f; }
            if (!ground) { rate = rate * 0.5f; } Follow(ref tx, ref tz, ref rate, ground);
            float turn = turn_rate * 2.0f; if (footing == RETREAT) { turn = M.Max(turn, M.Abs(Wrap(faceTo - yaw)) / M.Max(dt, Windup(cut) * 0.9f - t)); } // running away, he has to spin round before the blade comes through
            yaw = TurnTo(yaw, faceTo, turn * dt);
        }
        else if (state == DASH)
        {
            float quick = torn ? 0.55f : 1.0f; vx = dashX * dash_speed * quick; vz = dashZ * dash_speed * quick; tx = vx; tz = vz; vy = 0.0f;
            yaw = TurnTo(yaw, Deg(M.Atan2(dashX, dashZ)), turn_rate * 2.0f * dt);
            if (t >= dash_time || Arrives())
            {
                float keep = 0.0f; if (mag > 0.2f) { keep = dash_exit_speed; }
                vx = dashX * keep; vz = dashZ * keep; dashCd = dash_cooldown; Enter(MOVE);
            }
        }
        else if (state == SLIP) { tx = vx; tz = vz; rate = 0.0f; float drag = M.Exp(-(slipWay == BEAT ? 14.0f : 5.0f) * dt); vx = vx * drag; vz = vz * drag; tx = vx; tz = vz; if (t >= (slipWay == BEAT ? 0.30f : slip_time)) { Enter(MOVE); } }
        else if (state == REBOUND) { tx = wx * run_speed * 0.30f; tz = wz * run_speed * 0.30f; rate = decel * 0.45f; if (t >= stunFor) { Enter(MOVE); } } // the sword is still swinging away from him
        else if (state == STUN && t >= stunFor) { Enter(MOVE); }

        if (state != DASH)
        {
            float dx = tx - vx; float dz = tz - vz; float dl = M.Sqrt(dx * dx + dz * dz);
            float most = rate * dt; if (state == STUN || state == KO) { most = decel * 0.35f * dt; if (flung && !ground) { most = 2.0f * dt; } else if (tripped && Rules()) { most = decel * 0.6f * dt; } else if (Melee() && !ground && juggle > 0) { most = 3.0f * dt; } }
            if (dl <= most || dl < 0.0001f) { vx = tx; vz = tz; } else { vx = vx + dx / dl * most; vz = vz + dz / dl * most; }
            if (!ground)
            {
                if (jumping && vy > 0.0f && !c.jumpHeld) { vy = vy * short_hop; jumping = false; }
                float g = gravity; if (vy < 0.0f) { g = g * fall_gravity; }
                if (super) { g = super_gravity; float slow = Clamp(1.0f - M.Abs(vy) / 9.0f, 0.0f, 1.0f); g = g * (1.0f + (super_hang - 1.0f) * slow); }
                g = Weight(g); vy = vy - g * dt;
                if (super && c.jumpHeld && vy < -super_glide) { vy = M.Min(-super_glide, vy + (g + 60.0f) * dt); }
            }
        }
        bool stood = Grounded(); x = x + vx * dt; z = z + vz * dt; y = y + vy * dt; FindGround(stood);
        if (Grounded())
        {
            if (super && vy < -9.0f) { Slam(-vy); }
            else if (vy < -4.0f) { landT = 0.0f; events = events | EV_LAND; }
            super = false;
            y = under; vy = 0.0f; if (state == CUT && smashing && !smashed) { Smash(); }
        }
        if (flung) { StepFlung(wx, wz, dt); }
        Walls();

        if (state == CUT)
        {
            SwingSound();
            if (!hurled && t >= Windup(cut) + Active(cut) * 0.4f) { Hurl(); }
            if (!cutHit && !smashing) { TryHit(); }
            HitMagic(); HitRival(); if (state == CUT && Skilled()) { if (cut == OVERHEAD && !smashing) { StepFinisher(rival); } if (state == CUT && !touched && (cutHit || foesCut != 0 || stonesCut != 0 || (bodyCut & 2) != 0)) { Touch(); } }
            if (state == CUT && t >= (Skilled() ? EndOf() : Windup(cut) + Active(cut) + Recovery(cut))) { Enter(MOVE); }
        }
        if (BagOn()) { StepBag(dt); }
        StepPose(dt);
        StepMotion(dt);
    }

    // ---- Super jump ----
    public void Launch()
    {
        Spend(super_breath * M.Max(super_least, charge)); float high = super_height * M.Max(super_least, charge); charging = false; blocking = false; charge = 0.0f; ClearQueue(); Enter(MOVE);
        super = true; jumping = false; airT = coyote + 1.0f; airDash = false; vy = M.Sqrt(2.0f * super_gravity * high); y = under + 0.01f;
        AddShake(0.35f + high * 0.015f); events = events | EV_LAUNCH;
    }

    public void Slam(float speed)
    {
        slam = Clamp((speed - 6.0f) / 26.0f, 0.15f, 1.0f); slamT = 0.0f; landT = 0.0f; freeze = 0.03f + 0.05f * slam; AddShake(0.4f + 0.8f * slam); events = events | EV_SLAM;
        if (Fighting()) { float ex = rival.x - x; float ez = rival.z - z; float e = M.Max(0.3f, M.Sqrt(ex * ex + ez * ez)); if (e < 4.0f && M.Abs(rival.y - y) < 1.5f) { rival.Suffer(x, z, 24.0f * slam * (1.0f - e / 5.0f), ex / e * 7.0f, ez / e * 7.0f, slam > 0.5f); } return; }
        float bx = bagX - x; float bz = bagZ - z; float d = M.Sqrt(bx * bx + bz * bz);
        if (d < 5.0f && d > 0.01f && y < 1.0f && BagOn()) { float k = super_slam * slam * (1.0f - d / 5.0f) * 1.6f / d; bagVX = bagVX + bx * k; bagVZ = bagVZ + bz * k; bagSquash = 0.5f * slam; if (bagState != 0) { bagState = 0; bagT = 0.0f; } }
    }

    // ---- Cuts ----
    public float Windup(int k) { if (stabbing && k == OVERHEAD) { return stab_windup; } if (smashing && k == OVERHEAD) { return smash_windup; } if (weapon == SPEAR) { return Of(k, jab_windup, longjab_windup, sweep_windup, throw_windup); } if (k == STRIKE3) { return third_windup; } if (linked && state == CUT && Skilled()) { return k == OVERHEAD ? finish_quick : Quick(k); } if (swordTell > 0.0f && k != STRIKE2) { return Quick(k) + swordTell; } return Quick(k); }
    float Quick(int k) { if (k == OVERHEAD) { return over_windup; } if (k == THRUST) { return thrust_windup; } return side_windup; }
    public float Active(int k) { if (weapon == SPEAR) { return Of(k, jab_active, longjab_active, sweep_active, 0.10f); } if (k == STRIKE3) { return third_active; } if (k == OVERHEAD) { return over_active; } if (k == THRUST) { return thrust_active; } return side_active; }
    public float Recovery(int k) { return Skilled() && state == CUT && k == cut && !touched && t > Windup(k) + Active(k) ? Settle(k) + whiff_more + slipOpen : Settle(k); } // a miss takes longer to come back from
    float Settle(int k) { if (stabbing && k == OVERHEAD) { return stab_recovery; } if (smashing && k == OVERHEAD) { return smash_recovery; } if (weapon == SPEAR) { return Of(k, jab_recovery, longjab_recovery, sweep_recovery, 0.40f); } if (k == STRIKE3) { return third_recovery; } if (k == OVERHEAD) { return over_recovery; } if (k == THRUST) { return thrust_recovery; } return side_recovery; }
    public float CancelAt(int k) { if ((stabbing || smashing) && k == OVERHEAD) { return 1.0f; } if (weapon == SPEAR) { return Of(k, jab_cancel, longjab_cancel, sweep_cancel, 0.45f); } if (k == STRIKE3) { return third_cancel; } if (k == OVERHEAD) { return over_cancel; } if (k == THRUST) { return thrust_cancel; } return side_cancel; }
    public float Lunge(int k) { if (weapon == SPEAR) { return Of(k, jab_lunge, longjab_lunge, sweep_lunge, 2.5f); } if (k == STRIKE3) { return third_lunge; } if (k == OVERHEAD) { return over_lunge; } if (k == THRUST) { return thrust_lunge; } return side_lunge; }
    public float Reach(int k) { if (weapon == SPEAR) { return Of(k, jab_reach, longjab_reach, sweep_reach, 0.0f); } if (k == STRIKE3) { return third_reach; } if (k == OVERHEAD) { return over_reach; } if (k == THRUST) { return thrust_reach; } return side_reach; }
    public float Arc(int k) { if (k == STRIKE3) { return third_arc; } if (k == OVERHEAD) { return over_arc; } if (k == THRUST) { return thrust_arc; } return side_arc; }
    public float Damage(int k) { if (weapon == SPEAR) { return Of(k, jab_damage, longjab_damage, sweep_damage, throw_damage); } if (k == STRIKE3) { return third_damage; } if (k == OVERHEAD) { return over_damage; } if (k == THRUST) { return thrust_damage; } return side_damage; }
    public float Knock(int k) { if (weapon == SPEAR) { return Of(k, jab_knock, longjab_knock, sweep_knock, 0.0f); } if (k == STRIKE3) { return third_knock; } if (k == OVERHEAD) { return over_knock; } if (k == THRUST) { return thrust_knock; } return side_knock; }
    public float Freeze(int k) { if (weapon == SPEAR) { return Of(k, 0.045f, 0.09f, 0.09f, 0.0f); } if (k == STRIKE3) { return third_freeze; } if (k == OVERHEAD) { return over_freeze; } if (k == THRUST) { return thrust_freeze; } return side_freeze; }

    public bool Recovered() { return Skilled() && state == CUT ? Free() : t >= Windup(cut) + Active(cut) + Recovery(cut) * CancelAt(cut); }

    // Left click is always a side cut. It travels the way the dot is moving; with the dot still, sides alternate.
    // aim_dot: 0 = never, 1 = always, 2 = only while guarding (a cut thrown from guard counts as guarding)
    public bool DotWanted(Controls c)
    {
        if (aim_dot < 0.5f || robot || weapon == BOW || cocking) { return false; }
        if (aim_dot < 1.5f) { return true; }
        return c.block && Grounded() && state != STUN && state != DASH;
    }
    // Any direction the mouse is moving becomes the direction of the cut
    public bool Angled() { return dotCut && cut_angle > 0.5f; }
    public bool IsSide(int k) { return k == 0 || k == TO_LEFT || k == TO_RIGHT; }
    public int SideOf(float angle) { if (M.Abs(angle) > 90.0f) { return TO_LEFT; } return TO_RIGHT; }
    public void ReadAngle()
    {
        float f = M.Sqrt(flickX * flickX + flickY * flickY);
        if (f > 2.5f && f > bufFlick) { bufFlick = f; bufAngle = Deg(M.Atan2(flickY, flickX)); }
    }
    public void SetAngle(float angle)
    {
        cutAngle = angle; cut = SideOf(angle); lastSide = cut;
        cutRoll = angle; if (cut == TO_LEFT) { cutRoll = Wrap(angle - 180.0f); }
    }

    // The left-click combo: three strikes, each starting where the last one ended
    public int strike = 0; public float strikeAge = 9.0f;
    public bool Combo() { return strikes > 0.5f && cut_angle < 0.5f; }
    public bool InStrike() { return state == CUT && cut >= STRIKE1; }
    public int NextStrike()
    {
        if (strikeAge > strike_window || (float)strike >= strikes || strike >= 3) { strike = 0; }
        strike = strike + 1; return STRIKE1 + strike - 1;
    }

    public int PickSide(Controls c)
    {
        if (Combo()) { return 0; }
        if (bufDot && cut_angle > 0.5f)
        {
            if (flickX * flickX + flickY * flickY > 6.25f) { return SideOf(Deg(M.Atan2(flickY, flickX))); }
            if (c.moveX > 0.4f) { return TO_RIGHT; }
            if (c.moveX < -0.4f) { return TO_LEFT; }
            return 0;
        }
        if (!bufDot)
        {
            float ax = M.Abs(flickX); float ay = M.Abs(flickY);
            if (ax > 2.5f || ay > 2.5f)
            {
                if (ay > ax) { if (flickY > 0.0f) { return OVERHEAD; } return THRUST; }
                if (flickX > 0.0f) { return TO_RIGHT; }
                return TO_LEFT;
            }
            if (c.moveX > 0.4f) { return TO_RIGHT; }
            if (c.moveX < -0.4f) { return TO_LEFT; }
            return 0;
        }
        if (flickX > flick_degrees) { return TO_RIGHT; }
        if (flickX < -flick_degrees) { return TO_LEFT; }
        return 0;
    }

    public void StartCut(int kind, float wx, float wz, float mag, bool on = false)
    {
        if (kind == 0 && Combo()) { kind = NextStrike(); } else { strike = 0; }
        footing = stance; // what he holds as the cut starts decides, and stays decided until the next one
        if (kind == 0) { kind = TO_LEFT; if (lastSide == TO_LEFT) { kind = TO_RIGHT; } }
        if (kind == TO_LEFT || kind == TO_RIGHT) { lastSide = kind; }
        cut = kind; cutHit = false; stonesCut = 0; foesCut = 0; bodyCut = 0; stabbing = kind == OVERHEAD && !on && StabReady(); smashing = kind == OVERHEAD && !on && SmashReady(); Commit(kind, on);
        dotCut = bufDot; swipeLock = false; cutRoll = 0.0f; cutAngle = 0.0f; if (kind == TO_LEFT) { cutAngle = 180.0f; }
        if (Angled() && IsSide(kind) && bufFlick > 0.0f) { SetAngle(bufAngle); }
        if (footing == RETREAT) { wx = M.Sin(Rad(camYaw)); wz = M.Cos(Rad(camYaw)); mag = 1.0f; } // stepping back, he cuts ahead of the camera, not the way he is walking
        if (dotCut) { AimCut(); } else { SteerCut(wx, wz, mag); }
        PickStep(kind); Enter(CUT); if (stabbing) { StartStab(); } if (smashing) { StartSmash(); }
        swung = false;
    }

    // The swing sound swells before its loudest moment, so it starts early and peaks as the blade moves.
    public void SwingSound()
    {
        float lead = swing_lead; if (cut == OVERHEAD || cut == STRIKE3) { lead = lead * 1.2f; } // the overhead plays deeper, so it swells slower
        if (swung || t < Windup(cut) - lead) { return; }
        swung = true;
        if (cut == OVERHEAD || cut == STRIKE3) { events = events | EV_HEAVY; } else { events = events | EV_SWING; }
    }

    // Points the cut at the dot, up and down as well as left and right.
    public void AimCut()
    {
        float bx = MarkX() - x; float bz = MarkZ() - z;
        if (drawn)
        {
            if (tgtBag) { faceTo = Deg(M.Atan2(bx, bz)); cutPitch = tgtPitch; return; }
            float ax = tgtX - x; float az = tgtZ - z; float al = M.Sqrt(ax * ax + az * az);
            if (al > 0.6f) { faceTo = Deg(M.Atan2(ax, az)); }
            cutPitch = Clamp(Deg(M.Atan2(tgtY - (y + 1.25f), M.Max(0.6f, al))), -45.0f, 50.0f);
            return;
        }
        faceTo = aimYaw; cutPitch = aimPitch;
        if (M.Sqrt(bx * bx + bz * bz) > aim_range) { return; }
        float toBag = Deg(M.Atan2(bx, bz));
        // Swiping through the target: aim where the dot was when the swipe began, not where the swipe carried it.
        if (Angled() && bufFlick > 0.0f && offBag < 0.18f) { swipeLock = true; }
        if (swipeLock) { faceTo = toBag; cutPitch = bagPitch; return; }
        if (M.Abs(Wrap(toBag - faceTo)) < aim_angle) { faceTo = toBag; }
    }

    // No-dot mode: your movement keys steer the cut, and a nearby bag pulls it in.
    public void SteerCut(float wx, float wz, float mag)
    {
        cutPitch = 0.0f; faceTo = yaw; if (mag > 0.3f) { faceTo = Deg(M.Atan2(wx, wz)); }
        float best = 99.0f; float want = faceTo;
        if (BagOn()) { Consider(bagX, bagZ, 0.0f, wx, wz, mag, ref best, ref want); }
        else if (rival != null)
        {
            if (!rival.fallen && M.Abs(rival.y - y) < (Melee() && rival.Trapped() ? 4.0f : 2.4f)) { Consider(rival.x, rival.z, -1.2f, wx, wz, mag, ref best, ref want); }
            if (rival.MageHere() && M.Abs(rival.mageY - 0.6f - (y + 1.1f)) < 3.0f) { Consider(rival.mageX, rival.mageZ, -1.0f, wx, wz, mag, ref best, ref want); }
        }
        for (int i = 0; i < foes.Length; i++) { if (foes[i].on && M.Abs(foes[i].at.y - y) < 2.2f) { Consider(foes[i].at.x, foes[i].at.z, -1.5f, wx, wz, mag, ref best, ref want); } } // enemies first
        for (int i = 0; i < COLUMN; i++) { if (StoneTop(i) > 0.4f) { Consider(stones[i].x, stones[i].z, 0.6f, wx, wz, mag, ref best, ref want); } }
        faceTo = want;
    }

    // A target close to where he is heading pulls the cut in. Lower score wins.
    void Consider(float px, float pz, float handicap, float wx, float wz, float mag, ref float best, ref float want)
    {
        float bx = px - x; float bz = pz - z; float d = M.Sqrt(bx * bx + bz * bz); if (d >= 5.0f) { return; }
        float to = Deg(M.Atan2(bx, bz)); float off = M.Abs(Wrap(to - faceTo)); bool pushed = off < 70.0f; bool close = d < Reach(cut) + 1.0f;
        bool looking = M.Abs(Wrap(to - yaw)) < 70.0f || M.Abs(Wrap(to - camYaw)) < 70.0f; if (!pushed && !(close && looking)) { return; }
        float score = d + off * 0.03f + handicap; if (score < best) { best = score; want = to; }
    }

    // Finds what the dot is over: the bag, a pillar, the floor, or open air.
    public void Aim()
    {
        Cast(dotX, dotY, 0.04f); aimX = castX; aimY = castY; aimZ = castZ; aimOnBag = castBag;
        float dx = aimX - x; float dz = aimZ - z; float flat = M.Sqrt(dx * dx + dz * dz);
        aimYaw = camYaw; if (flat > 0.6f) { aimYaw = Deg(M.Atan2(dx, dz)); }
        aimPitch = PitchTo(aimY, flat);
        float qx = MarkX() - x; float qz = MarkZ() - z;
        aimInReach = aimOnBag && M.Sqrt(qx * qx + qz * qz) - BAG_R < side_reach;
    }

    public float PitchTo(float high, float flat) { return Clamp(Deg(M.Atan2(high - (y + 1.25f), M.Max(0.6f, flat))), -45.0f, 50.0f); }
    public float TanHalf() { float h = Rad(fov * 0.5f); return M.Sin(h) / M.Cos(h); }

    // What lies under a spot on the screen. pad widens the bag a little.
    public void Cast(float sx, float sy, float pad)
    {
        float cy = Rad(camYaw); float cp = Rad(camPitch); float th = TanHalf();
        float ux = M.Sin(cy) * M.Cos(cp); float uy = -M.Sin(cp); float uz = M.Cos(cy) * M.Cos(cp);
        float ox = camX - ux * camBack + M.Cos(cy) * CamSide(); float oz = camZ - uz * camBack - M.Sin(cy) * CamSide();
        float oy = M.Max(0.25f, camY + CamHigh() - uy * camBack);
        // forward + right + up, by how far the spot is from the middle
        float fx = ux + M.Cos(cy) * sx * th + M.Sin(cy) * M.Sin(cp) * sy * th;
        float fy = uy + M.Cos(cp) * sy * th;
        float fz = uz - M.Sin(cy) * sx * th + M.Cos(cy) * M.Sin(cp) * sy * th;
        float fl = M.Sqrt(fx * fx + fy * fy + fz * fz); fx = fx / fl; fy = fy / fl; fz = fz / fl;
        float skip = camBack * 0.85f; float best = 40.0f; castBag = false; // ignore anything between the camera and you
        if (fy < -0.001f) { float f = -oy / fy; if (f > skip && f < best) { best = f; } }
        for (int i = 0; i < PILLARS; i++)
        {
            float h = RayPost(ox, oz, fx, fz, PillarX(i), PillarZ(i), PILLAR_R);
            if (h > skip && h < best && oy + fy * h < StoneTop(COLUMN + i)) { best = h; }
        }
        float b = RayPost(ox, oz, fx, fz, MarkX(), MarkZ(), BAG_R + pad); float by = oy + fy * b;
        if (b > skip * 0.75f && b < best && by > 0.38f - pad && by < 1.95f + pad) { best = b; castBag = true; }
        castX = ox + fx * best; castY = oy + fy * best; castZ = oz + fz * best;
    }

    // ---- Drawing and queueing cuts ----
    // Looks along a line for the bag, middle first. Leaves the cast on the bag if found, otherwise on the middle of the line.
    public bool FindOnLine(float ax, float ay, float bx, float by)
    {
        for (int i = 0; i <= 12; i++)
        {
            float k = 0.5f + (float)((i + 1) / 2) / 12.0f; if (i % 2 == 0) { k = 1.0f - k; }
            Cast(ax + (bx - ax) * k, ay + (by - ay) * k, 0.2f);
            if (castBag) { return true; }
        }
        // Fast strokes often pass just over or under. If any part of the line points at a nearby bag, it still counts.
        float qx = MarkX() - x; float qz = MarkZ() - z; float reachable = M.Sqrt(qx * qx + qz * qz);
        if (reachable < aim_range && draw_help > 0.0f)
        {
            float toBag = Deg(M.Atan2(qx, qz)); float half = Deg(M.Atan2(BAG_R, M.Max(0.5f, reachable)));
            for (int i = 0; i <= 12; i++)
            {
                float k = (float)i / 12.0f; Cast(ax + (bx - ax) * k, ay + (by - ay) * k, 0.0f);
                float dx = castX - x; float dz = castZ - z;
                if (dx * dx + dz * dz > 0.3f && M.Abs(Wrap(Deg(M.Atan2(dx, dz)) - toBag)) < half + draw_help) { return true; }
            }
        }
        Cast((ax + bx) * 0.5f, (ay + by) * 0.5f, 0.0f);
        return false;
    }

    public void QueueLine(Controls c)
    {
        float dx = dotX - drawX; float dy = dotY - drawY;
        if (dx * dx + dy * dy > draw_min * draw_min)
        {
            float angle = Deg(M.Atan2(dy, dx)); QueueCut(SideOf(angle), angle, drawX, drawY, dotX, dotY);
            return;
        }
        // A tap without drawing: a level cut at the dot
        int kind = 0; if (c.moveX > 0.4f) { kind = TO_RIGHT; } if (c.moveX < -0.4f) { kind = TO_LEFT; }
        QueueCut(kind, 0.0f, dotX, dotY, dotX, dotY);
    }

    public void QueueCut(int kind, float angle, float ax, float ay, float bx, float by)
    {
        if (queued >= QUEUE || (float)queued >= cut_queue) { return; }
        bool on = FindOnLine(ax, ay, bx, by); int q = queued; queued = queued + 1;
        if (on) { castY = Clamp(castY, 0.55f, 1.6f); } // the edge of the bag still means the bag
        float dx = castX - x; float dz = castZ - z;
        qKind[q] = kind; qAngle[q] = angle; qBag[q] = on; qPitch[q] = PitchTo(castY, M.Sqrt(dx * dx + dz * dz));
        qAimX[q] = castX; qAimY[q] = castY; qAimZ[q] = castZ; qX0[q] = ax; qY0[q] = ay; qX1[q] = bx; qY1[q] = by;
    }

    public void ClearQueue() { queued = 0; drawing = false; }

    public void StartQueued()
    {
        int kind = qKind[0]; float angle = qAngle[0]; bool line = qX0[0] != qX1[0] || qY0[0] != qY1[0];
        tgtBag = qBag[0]; tgtPitch = qPitch[0]; tgtX = qAimX[0]; tgtY = qAimY[0]; tgtZ = qAimZ[0];
        for (int i = 1; i < queued; i++)
        {
            qKind[i - 1] = qKind[i]; qAngle[i - 1] = qAngle[i]; qBag[i - 1] = qBag[i]; qPitch[i - 1] = qPitch[i];
            qAimX[i - 1] = qAimX[i]; qAimY[i - 1] = qAimY[i]; qAimZ[i - 1] = qAimZ[i];
            qX0[i - 1] = qX0[i]; qY0[i - 1] = qY0[i]; qX1[i - 1] = qX1[i]; qY1[i - 1] = qY1[i];
        }
        queued = queued - 1; drawn = true; bufDot = true; bufFlick = 0.0f;
        StartCut(kind, 0.0f, 0.0f, 0.0f);
        if (line) { SetAngle(angle); }
    }

    // Distance along a ray to an upright post, or -1
    public static float RayPost(float ox, float oz, float fx, float fz, float cx, float cz, float r)
    {
        float a = fx * fx + fz * fz; if (a < 0.0001f) { return -1.0f; }
        float dx = ox - cx; float dz = oz - cz; float b = dx * fx + dz * fz; float q = b * b - a * (dx * dx + dz * dz - r * r);
        if (q < 0.0f) { return -1.0f; }
        return (-b - M.Sqrt(q)) / a;
    }

    public bool BagInFace(float dist)
    {
        float bx = MarkX() - x; float bz = MarkZ() - z; if (Fighting()) { if (rival.fallen || M.Abs(rival.y - y) > 1.8f) { return false; } dist = dist - 0.2f; }
        if (M.Sqrt(bx * bx + bz * bz) > dist) { return false; }
        return M.Abs(Wrap(Deg(M.Atan2(bx, bz)) - faceTo)) < 60.0f;
    }

    public void TryHit()
    {
        if (!BagOn()) { return; } float p = (t - Windup(cut)) / Active(cut);
        if (p < 0.0f || p > 1.0f) { return; }
        p = Whip(p);
        float bx = bagX - x; float bz = bagZ - z; float d = M.Sqrt(bx * bx + bz * bz);
        if (d - BAG_R > Reach(cut) || y > 2.1f) { return; }
        float rel = Wrap(Deg(M.Atan2(bx, bz)) - yaw);
        // The bag has width: clipping its edge counts.
        float edge = 90.0f; if (d > BAG_R + 0.02f) { edge = Deg(M.Atan2(BAG_R, M.Sqrt(d * d - BAG_R * BAG_R))); }
        float wide = Arc(cut) * 0.5f + edge;
        if (cutRoll != 0.0f) { wide = edge + Arc(cut) * 0.5f * (1.0f - 0.8f * M.Abs(M.Sin(Rad(cutRoll)))); }
        if (weapon == SPEAR) { if (!Pierced(rel, edge, p)) { return; } }
        else {
        if (!dotCut) { wide = 100.0f; if (cut == OVERHEAD) { wide = 30.0f; } if (cut == STRIKE3) { wide = 60.0f; } if (cut == THRUST) { wide = 18.0f; } }
        if (M.Abs(rel) > wide) { return; }
        // A side cut lands when the blade reaches the bag, not when the swing starts.
        float across = rel * M.Cos(Rad(cutRoll)); // a steep cut meets the bag as it passes the middle
        if (cut == STRIKE2 && Sweep(p) < rel) { return; }
        if (cut == STRIKE1 && Sweep(p) > rel) { return; }
        if (cut == TO_RIGHT && Sweep(p) < across) { return; }
        if (cut == TO_LEFT && Sweep(p) > across) { return; }
        if ((cut == OVERHEAD || cut == STRIKE3) && p < 0.55f) { return; }
        if (cut == THRUST && p < 0.3f) { return; }
        }
        // Aim over or under the bag and you miss it. The overhead sweeps top to bottom, so height does not matter.
        float high = y + 1.25f + M.Sin(Rad(cutPitch)) / M.Cos(Rad(cutPitch)) * M.Max(0.0f, d - BAG_R);
        if (dotCut && cut != OVERHEAD && cut != STRIKE3 && (high < 0.25f || high > 2.1f)) { return; }
        cutHit = true; float hurt = Skilled() ? Hurts() : Damage(cut); Count(Vec(bagX, 2.2f, bagZ), hurt, false); combo = combo + 1; comboT = 0.0f; totalDamage = totalDamage + hurt;
        if (!Rules()) { guard = M.Min(guard_max, guard + guard_on_hit); }
        float fx = M.Sin(Rad(yaw)); float fz = M.Cos(Rad(yaw));
        float side = 0.0f; if (cut == TO_RIGHT) { side = 0.75f * M.Cos(Rad(cutRoll)); } if (cut == TO_LEFT) { side = -0.75f * M.Cos(Rad(cutRoll)); }
        if (cut == STRIKE1) { side = -0.6f; } if (cut == STRIKE2) { side = 0.6f; } if (cut == STRIKE3) { side = -0.2f; } if (weapon == SPEAR) { side = cut == OVERHEAD ? -1.1f : 0.0f; }
        hitSpot = Vec(bagX - bx / M.Max(d, 0.01f) * 0.42f, 1.2f, bagZ - bz / M.Max(d, 0.01f) * 0.42f); hitWay = Vec(fx + fz * side, 0.0f, fz - fx * side); float k = Knock(cut); if (Skilled() && cut == OVERHEAD) { k = k * (1.6f + 0.5f * chain); }
        bagVX = bagVX * 0.3f + (fx + fz * side) * k; bagVZ = bagVZ * 0.3f + (fz - fx * side) * k;
        bagSquash = 0.3f + 0.35f * M.Max(0.0f, -M.Sin(Rad(cutAngle))) * M.Abs(M.Sin(Rad(cutRoll))); if (cut == OVERHEAD || cut == STRIKE3) { bagSquash = 0.8f; }
        bagState = 0; bagT = 0.0f;
        freeze = Freeze(cut); AddShake(Damage(cut) / 28.0f);
        if (cut == OVERHEAD || cut == STRIKE3) { events = events | EV_BIGHIT; } else { events = events | EV_HIT; }
        if (y > under && vy < 2.0f) { vy = 2.0f; }
    }

    // ---- Sandbag ----
    public void StepBag(float dt)
    {
        bagSquash = bagSquash * M.Exp(-9.0f * dt); bagT = bagT + dt;
        float px = x - bagX; float pz = z - bagZ; float d = M.Sqrt(px * px + pz * pz); if (d < 0.001f) { d = 0.001f; }
        if (bagState == 0)
        {
            bagVX = bagVX + (-bag_spring * bagX - bag_damp * bagVX) * dt; bagVZ = bagVZ + (-bag_spring * bagZ - bag_damp * bagVZ) * dt;
            bagX = bagX + bagVX * dt; bagZ = bagZ + bagVZ * dt;
            float r = M.Sqrt(bagX * bagX + bagZ * bagZ);
            if (r > 2.2f) { bagX = bagX * 2.2f / r; bagZ = bagZ * 2.2f / r; bagVX = bagVX * 0.5f; bagVZ = bagVZ * 0.5f; }
            if (bagFights && bagT > bag_every && d < 4.5f)
            {
                bagState = 1; bagT = 0.0f; bagFromX = bagX; bagFromZ = bagZ;
                bagDirX = px / d; bagDirZ = pz / d; bagVX = 0.0f; bagVZ = 0.0f;
            }
        }
        else if (bagState == 1)
        {
            float p = Clamp(bagT / bag_warn, 0.0f, 1.0f); float e = 1.0f - (1.0f - p) * (1.0f - p);
            bagX = bagFromX + (-bagDirX * 1.1f - bagFromX) * e; bagZ = bagFromZ + (-bagDirZ * 1.1f - bagFromZ) * e;
            if (p >= 1.0f)
            {
                bagState = 2; bagT = 0.0f; bagFromX = bagX; bagFromZ = bagZ;
                float qx = x; float qz = z; float ql = M.Sqrt(qx * qx + qz * qz); if (ql < 0.001f) { ql = 0.001f; }
                float reachOut = Clamp(ql - 0.8f, 0.4f, 2.4f); bagDirX = qx / ql; bagDirZ = qz / ql;
                bagToX = bagDirX * reachOut; bagToZ = bagDirZ * reachOut;
            }
        }
        else
        {
            float p = Clamp(bagT / 0.1f, 0.0f, 1.0f);
            bagX = bagFromX + (bagToX - bagFromX) * p; bagZ = bagFromZ + (bagToZ - bagFromZ) * p;
            if (p >= 1.0f)
            {
                bagState = 0; bagT = 0.0f; bagVX = bagDirX * 3.0f; bagVZ = bagDirZ * 3.0f;
                px = x - bagX; pz = z - bagZ;
                if (M.Sqrt(px * px + pz * pz) < 1.35f && y < 1.4f && state != DASH) { TakeHit(); }
            }
        }
    }

    public void TakeHit() { TakeHitFrom(bagX, bagZ, true); }

    // Something at (px, pz) hits him. Returns true if he parried.
    public bool TakeHitFrom(float px, float pz, bool bag)
    {
        if (Fighting()) { float ex = x - px; float ez = z - pz; float e = M.Max(0.05f, M.Sqrt(ex * ex + ez * ez)); return Suffer(px, pz, foe_damage, ex / e * 5.0f, ez / e * 5.0f, false) == PARRIED; }
        float bx = px - x; float bz = pz - z; float bl = M.Max(0.01f, M.Sqrt(bx * bx + bz * bz)); float outX = -bx / bl; float outZ = -bz / bl; if (bag) { outX = bagDirX; outZ = bagDirZ; } guardSpot = Vec(x + bx / bl * 0.55f, y + 1.2f, z + bz / bl * 0.55f);
        bool facing = M.Abs(Wrap(Deg(M.Atan2(bx, bz)) - yaw)) < 90.0f;
        if (blocking && facing && blockT <= parry_window)
        {
            guard = M.Min(guard_max, guard + parry_refund); freeze = 0.10f; AddShake(0.5f);
            if (bag) { bagVX = -bagDirX * 10.0f; bagVZ = -bagDirZ * 10.0f; } events = events | EV_PARRY;
            return true;
        }
        if (blocking && facing)
        {
            guard = guard - block_cost; freeze = 0.04f; AddShake(0.3f); vx = outX * 6.0f; vz = outZ * 6.0f;
            if (bag) { bagVX = -bagDirX * 3.0f; bagVZ = -bagDirZ * 3.0f; } events = events | EV_BLOCK;
            if (guard > 0.0f) { return false; }
            guard = guard_max * 0.4f; blocking = false; stunFor = 0.9f; ClearQueue(); Enter(STUN); events = events | EV_BREAK;
            return false;
        }
        blocking = false; charging = false; charge = 0.0f; combo = 0; stunFor = 0.35f; ClearQueue(); Enter(STUN); freeze = 0.07f; AddShake(0.8f);
        vx = outX * 8.0f; vz = outZ * 8.0f; events = events | EV_HURT; return false;
    }

    public float GuardYaw()
    {
        if (robot) { return camYaw; } if (aim_dot > 0.5f) { return aimYaw; }
        float bx = MarkX() - x; float bz = MarkZ() - z;
        if (M.Sqrt(bx * bx + bz * bz) < 5.0f) { return Deg(M.Atan2(bx, bz)); }
        return camYaw;
    }

    // ---- Collisions ----
    public float PillarX(int i) { return stones[COLUMN + i].x; }
    public float PillarZ(int i) { return stones[COLUMN + i].z; }


    // Coming down onto something: slip off its edge instead of jumping sideways
    public void SlideOff(float cx, float cz, float r)
    {
        float dx = x - cx; float dz = z - cz; float d = M.Sqrt(dx * dx + dz * dz); if (d >= r) { return; }
        if (d < 0.02f) { dz = -1.0f; dx = 0.0f; d = 1.0f; }
        float step = M.Min(r - d, 9.0f * TICK); x = x + dx / d * step; z = z + dz / d * step;
    }

    public void PushOut(float cx, float cz, float r)
    {
        float dx = x - cx; float dz = z - cz; float d = M.Sqrt(dx * dx + dz * dz);
        if (d >= r) { return; }
        if (d < 0.001f) { dz = -1.0f; d = 1.0f; dx = 0.0f; }
        float nx = dx / d; float nz = dz / d; x = cx + nx * r; z = cz + nz * r;
        float into = vx * nx + vz * nz; if (into < 0.0f) { vx = vx - nx * into; vz = vz - nz * into; }
    }

    public void Walls()
    {
        StoneWalls(); PushApart(); WindWalls();
        if (y < 1.9f && BagOn())
        {
            float bx = x - bagX; float bz = z - bagZ;
            if (M.Sqrt(bx * bx + bz * bz) < BAG_R + BODY_R && bagState == 0) { bagVX = bagVX + vx * 0.05f; bagVZ = bagVZ + vz * 0.05f; }
            PushOut(bagX, bagZ, BAG_R + BODY_R);
        }
        float d = M.Sqrt(x * x + z * z); float edge = ARENA_R - BODY_R;
        if (d > edge)
        {
            float nx = x / d; float nz = z / d; x = nx * edge; z = nz * edge;
            float into = vx * nx + vz * nz; if (into > 0.0f) { vx = vx - nx * into; vz = vz - nz * into; OffTheWall(nx, nz, into); }
        }
    }

    // ---- Camera ----
    // In a match the camera stands further back and to the side, so he does not hide his opponent
    float CamFar() { float far = cam_distance + (Fighting() ? cam_match : 0.0f); far = far * (1.0f - 0.10f * tension) ; far = far + (doomFar - far) * doomIn; far = far + (3.7f - far) * killIn; return far + (bow_zoom - far) * aimIn; }
    float CamHigh() { return cam_height + 0.55f * aimIn * M.Max(0.0f, -M.Sin(Rad(camPitch + tilt))); } // aiming up lifts it, so it looks past his shoulder and not past his knees
    float CamSide() { float side = cam_shoulder + (Fighting() ? cam_match * 0.45f : 0.0f); side = side + (doomSide - side) * doomIn; side = side * (1.0f - killIn); return side + (0.62f - side) * aimIn; }

    // How far back the camera can go before a pillar or a stone gets between it and him
    float Room(float fx, float fy, float fz, float sideX, float sideZ)
    {
        float full = CamFar(); float best = full;
        for (int i = 0; i < stones.Length; i++)
        {
            float top = StoneTop(i); if (top < 0.5f) { continue; }
            float px = stones[i].x; float pz = stones[i].z; float r = StoneR(i) + (i < COLUMN ? 0.15f : 0.10f);
            float ox = camX + sideX; float oz = camZ + sideZ; if ((ox - px) * (ox - px) + (oz - pz) * (oz - pz) < r * r) { continue; }
            float hit = RayPost(ox, oz, -fx, -fz, px, pz, r); if (hit > 0.0f && hit < best && camY + CamHigh() - fy * hit < top) { best = hit; }
        }
        return M.Max(1.1f, best - 0.15f * (best < full ? 1.0f : 0.0f));
    }

    public void AddShake(float amount) { shake = M.Min(1.2f, shake + amount); }

    public void Camera(float dt)
    {
        aimIn = aimIn + ((aiming ? 1.0f : 0.0f) - aimIn) * (1.0f - M.Exp(-15.0f * dt)); if (aimIn < 0.001f) { aimIn = 0.0f; }
        doomIn = doomIn + ((doomer != null && !robot ? 1.0f : 0.0f) - doomIn) * (1.0f - M.Exp((doomer != null ? -14.0f : -6.0f) * dt)); if (doomIn < 0.001f) { doomIn = 0.0f; }
        KillCamera(dt); float k = 1.0f - M.Exp(-cam_follow * (1.0f - 0.6f * killIn) * dt);
        float px = prevX + (x - prevX) * alpha; float py = prevY + (y - prevY) * alpha; float pz = prevZ + (z - prevZ) * alpha;
        if (killIn > 0.0f && rival != null) { float half = 0.5f * killIn; px = px + (rival.x - px) * half; pz = pz + (rival.z - pz) * half; } // between the two of them
        camX = camX + (px - camX) * k; camZ = camZ + (pz - camZ) * k; float follow = py * 0.6f; if (py > 3.0f) { follow = py - 1.2f; }
        settled = settled + ((Grounded() && under > 0.3f ? 1.0f : 0.0f) - settled) * (1.0f - M.Exp(-7.0f * dt)); follow = follow + (py - follow) * M.Max(settled, aimIn); // up on a square top, or aiming: level with him, as on the arena floor. In the air it hangs lower, to show the height
        if (super) { camY = camY + (follow + vy * 0.022f - camY) * (1.0f - M.Exp(-26.0f * dt)); } else { camY = camY + (follow - camY) * k; }
        float lookDown = 0.0f; if (super && !aiming) { lookDown = Clamp((py - 5.0f) * 1.1f, 0.0f, 26.0f); } tilt = tilt + (lookDown - tilt) * (1.0f - M.Exp(-3.5f * dt)); // the higher he flies, the more of the arena you see
        float cy = Rad(camYaw); float cp = Rad(M.Min(camPitch + tilt, 72.0f));
        float fx = M.Sin(cy) * M.Cos(cp); float fy = -M.Sin(cp); float fz = M.Cos(cy) * M.Cos(cp);
        float room = Room(fx, fy, fz, M.Cos(cy) * CamSide(), -M.Sin(cy) * CamSide());
        if (fy > 0.05f) { room = M.Min(room, M.Max(0.95f, (camY + CamHigh() - M.Min(under, camY) - (0.35f + 0.60f * aimIn)) / fy)); } // looking up, it comes in close behind him instead of sinking into the ground
         if (dt <= 0.0f) { camBack = room; } else { camBack = camBack + (room - camBack) * (1.0f - M.Exp((room < camBack ? -30.0f : -4.0f) * dt)); }
        eyeX = camX - fx * camBack + M.Cos(cy) * CamSide(); eyeZ = camZ - fz * camBack - M.Sin(cy) * CamSide();
        eyeY = M.Max(0.25f, camY + CamHigh() - fy * camBack);
        punch = punch * M.Exp(-11.0f * dt); punchRoll = punchRoll * M.Exp(-9.0f * dt); eyeX = eyeX - fx * punch; eyeZ = eyeZ - fz * punch; // a hit pushes the camera in, being hit throws it back
        shake = shake * M.Exp(-9.0f * dt); shakeT = shakeT + dt;
        float s = shake * shake * 0.22f * cam_shake;
        eyeX = eyeX + M.Sin(shakeT * 97.0f) * s; eyeY = eyeY + M.Sin(shakeT * 113.0f + 1.0f) * s; eyeZ = eyeZ + M.Sin(shakeT * 89.0f + 2.0f) * s;
        eyeRoll = M.Sin(shakeT * 71.0f) * s * 9.0f + punchRoll;
        float want = 0.0f; if (state == DASH) { want = cam_dash_zoom; } if (charging) { want = -9.0f * charge; } if (super) { want = 15.0f * Clamp(M.Abs(vy) / 26.0f, 0.0f, 1.0f); }
        if (charging) { shake = M.Max(shake, 0.34f * charge * charge); }
        if (aimIn > 0.0f) { want = want * (1.0f - aimIn) - (9.0f + 7.0f * Drawn()) * aimIn; }
        want = want - standoff_zoom * Smooth(tension) * (1.0f - doomIn) - 13.0f * doomIn - 9.0f * killIn;
        fovKick = fovKick + (want - fovKick) * (1.0f - M.Exp(-16.0f * dt)); fov = cam_fov + fovMore + fovKick;
    }

    // ---- Small helpers ----
    public static float Rad(float d) { return d * 0.017453293f; }
    public static float Deg(float r) { return r * 57.29578f; }
    public static float Clamp(float v, float lo, float hi) { if (v < lo) { return lo; } if (v > hi) { return hi; } return v; }
    public static float Wrap(float a) { while (a > 180.0f) { a = a - 360.0f; } while (a < -180.0f) { a = a + 360.0f; } return a; }
    public static float TurnTo(float from, float to, float most) { float d = Wrap(to - from); return Wrap(from + Clamp(d, -most, most)); }
}

public static class FeelFile
{
    // Reads "name = value  # note" lines. Returns the names it did not recognise.
    public static string Apply(Sim sim, string text)
    {
        string bad = "";
        foreach (string raw in text.Split('\n'))
        {
            string line = raw; int hash = line.IndexOf('#'); if (hash >= 0) { line = line.Substring(0, hash); }
            int eq = line.IndexOf('='); if (eq < 0) { continue; }
            string name = line.Substring(0, eq).Trim(); string num = line.Substring(eq + 1).Trim();
            float v;
            if (!float.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out v) || !sim.Set(name, v)) { bad += name + " "; }
        }
        return bad;
    }
}
}
