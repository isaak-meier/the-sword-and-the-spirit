// The mage's cards: three pages of spells, what they cost, and two ways to hold them.
// Pattern: name a pattern of three cards and one of them comes up. Queue: pick a whole hand, then cast it in that order.
namespace SwordAndSpirit.Core
{
public partial class Sim
{
    public const int LANCE = 3, COMET = 4, PILLAR = 5, WALL = 6, QUAKE = 7, BOULDER = 8, SWORDMAN = 9, BOWMAN = 10, BIRD = 11, KINDS = 12; // star, stone and spirit are 0 to 2
    public static readonly int[][] Pages = { new[] { STAR, LANCE, COMET }, new[] { PILLAR, WALL, QUAKE, BOULDER }, new[] { SWORDMAN, BOWMAN, BIRD } };
    public static int PageOf(int kind) { return kind < SPELLS ? kind : kind <= COMET ? 0 : kind <= BOULDER ? 1 : 2; }
    public const int PATTERN = 1, LINED = 2, NO_CARD = -1, MIXED = 4;
    public const int NOTE_DRY = 30, NOTE_CARD = 31, NOTE_MANA = 32, NOTE_BLINK = 33, NOTE_SNARED = 34, NOTE_ORDER = 35, NOTE_MARK = 36, NOTE_TRAP = 37, NOTE_LANCE = 38, NOTE_QUAKE = 39, NOTE_BOLT = 40;

    public float mana = 60.0f;
    public int[] hand = new int[5]; public int handCount = 0; public int handNext = 0;  // the cards she holds, and which one is next
    public int openPage = -1;                                                          // queue: the page she has open, -1 = none yet
    public float drawnT = 9.0f; public float dryT = 9.0f; public bool lucky = false;     // seconds since a card came up, and since she lacked mana. lucky = drawn from the mixed pattern
    public bool holding = false; public float holdHigh = STONE_H; public float holdX = 0.0f; public float holdZ = 0.0f; // a pillar or a wall being shaped
    float coolT = 0.0f; float duePower = 1.0f; float dueHigh = STONE_H; float dueEndX = 0.0f; float dueEndZ = 0.0f; uint cardDice = 4242u;

    public bool Magic() { return card_system > 0.5f && Rules(); }
    public int CardSystem() { return card_system > 1.5f ? LINED : PATTERN; }
    public int HandSize() { return (int)Clamp(card_queue, 1.0f, 5.0f); }
    float CardRoll() { cardDice = unchecked(cardDice * 1664525u + 1013904223u); return (cardDice >> 8) / 16777216.0f; }

    // The card she would cast now
    public int Card() { if (handCount == 0 || handNext >= handCount || (CardSystem() == LINED && handCount < HandSize())) { return NO_CARD; } return hand[handNext]; }

    // What a card costs at the least. A taller pillar and a longer wall cost more: see Price
    public float Cost(int kind)
    {
        if (kind == STAR) { return star_mana; } if (kind == LANCE) { return lance_mana; } if (kind == COMET) { return comet_mana; } if (kind == PILLAR || kind == STONE) { return pillar_mana; } if (kind == WALL) { return wall_mana * 2.0f; }
        if (kind == QUAKE) { return quake_mana; } if (kind == BOULDER) { return boulder_mana; } if (kind == SWORDMAN) { return swordman_mana; } if (kind == BOWMAN) { return bowman_mana; } return bird_mana;
    }
    public float Price() { int k = Card(); if (k == NO_CARD) { return 0.0f; } if (!holding) { return Cost(k); } return k == PILLAR ? pillar_mana + M.Max(0.0f, holdHigh - STONE_H) * pillar_more : WallStones() * wall_mana; }

    void ClearCards() { mana = mana_start; handCount = 0; handNext = 0; openPage = -1; holding = false; coolT = 0.0f; drawnT = 9.0f; dryT = 9.0f; lucky = false; duePower = 1.0f; }

    // Changing between the two systems, or the size of the hand, starts with an empty one
    float systemWas = -1.0f;
    void Dry() { if (dryT > 0.25f) { dryT = 0.0f; Tell(NOTE_DRY, MageHand(), Vec(0.0f, 1.0f, 0.0f), 0.0f, false); } }
    void OpenPage(int page) { if (page != spell) { spell = page; spellT = 0.0f; events = events | EV_PAGE; } }

    void StepCards(ref Controls c, float dt)
    {
        coolT = coolT - dt; drawnT = drawnT + dt; dryT = dryT + dt; float now = card_system * 10.0f + HandSize(); if (now != systemWas) { systemWas = now; lucky = false; handCount = 0; handNext = 0; openPage = -1; holding = false; }
        if (c.card > 0) { if (CardSystem() == PATTERN) { DrawPattern(c.card); } else { PickCard(c.card); } }
        int k = Card(); if (k != NO_CARD) { OpenPage(PageOf(k)); }
        if (boulder.on && c.light) { BreakBoulder(); return; } // a click sets it down hard
        if (k == NO_CARD) { holding = false; return; } if (warding || c.block || downT > 0.0f) { holding = false; return; }
        if (holding)
        {
            holdHigh = Clamp(holdHigh, 0.8f, M.Min(pillar_most, STONE_H + M.Max(0.0f, mana - pillar_mana) / M.Max(0.1f, pillar_more))); if (c.lightHeld) { return; }
            holding = false; if (k == PILLAR) { Spend(k, pillar_mana + M.Max(0.0f, holdHigh - STONE_H) * pillar_more); } else { wallDue = WallStones(); Spend(k, wallDue * wall_mana); } return;
        }
        if (!c.light || castDue || coolT > 0.0f) { return; } if (mana < Cost(k)) { Dry(); return; }
        if (k == PILLAR || k == WALL) { holdX = spotX; holdZ = spotZ; holdHigh = STONE_H; if (k == PILLAR) { MakeRoom(ref holdX, ref holdZ); } if (c.lightHeld) { holding = true; return; } wallDue = 2; }
        Spend(k, Cost(k));
    }

    void Spend(int kind, float cost)
    {
        mana = M.Max(0.0f, mana - cost); castKind = kind; castT = 0.0f; castDue = true; coolT = card_every; duePower = lucky ? pattern_power : 1.0f; lucky = false; dueMage = aimMage && kind == STAR; dueHigh = holdHigh;
        if (kind <= STAR || kind == LANCE || kind == COMET) { dueX = starSpot.x; dueY = starSpot.y; dueZ = starSpot.z; } else if (kind == PILLAR || kind == WALL) { dueX = holdX; dueY = 0.0f; dueZ = holdZ; dueEndX = spotX; dueEndZ = spotZ; } else { dueX = spotX; dueY = 0.0f; dueZ = spotZ; }
        events = events | EV_CAST; handNext = handNext + 1; if (handNext >= handCount) { handCount = 0; handNext = 0; openPage = -1; }
    }

    // 1, 2, 3 = the three pages. 4 = one from each page: nobody knows what comes, so it is stronger
    void DrawPattern(int which)
    {
        if (handCount > 0 || which > MIXED) { return; } int[] from = which < MIXED ? Pages[which - 1] : new[] { Any(0), Any(1), Any(2) }; int can = 0; for (int i = 0; i < from.Length; i++) { if (Cost(from[i]) <= mana) { can = can + 1; } } if (can == 0) { Dry(); return; }
        int pick = (int)(CardRoll() * 0.99999f * can); for (int i = 0; i < from.Length; i++) { if (Cost(from[i]) > mana) { continue; } if (pick == 0) { hand[0] = from[i]; break; } pick = pick - 1; }
        handCount = 1; handNext = 0; lucky = which == MIXED; drawnT = 0.0f; Tell(NOTE_CARD, MageHand(), Vec(0.0f, 1.0f, 0.0f), lucky ? 1.0f : 0.0f, true);
    }
    int Any(int page) { return Pages[page][(int)(CardRoll() * 0.99999f * Pages[page].Length)]; }

    // First a page, then a card on it
    void PickCard(int which)
    {
        if (handCount >= HandSize()) { return; } lucky = false; if (openPage < 0) { if (which <= Pages.Length) { openPage = which - 1; OpenPage(openPage); } return; }
        if (which > Pages[openPage].Length) { return; } hand[handCount] = Pages[openPage][which - 1]; handCount = handCount + 1; handNext = 0; openPage = -1; drawnT = 0.0f; Tell(NOTE_CARD, MageHand(), Vec(0.0f, 1.0f, 0.0f), handCount * 0.2f, handCount == HandSize());
    }

    // How many stones the wall she is drawing has
    public int WallStones()
    {
        float dx = spotX - holdX; float dz = spotZ - holdZ; int n = 1 + (int)(M.Sqrt(dx * dx + dz * dz) / WALL_STEP + 0.5f); int most = (int)M.Min(OURS - 2, mana / M.Max(0.1f, wall_mana)); return n < 1 ? 1 : n > most ? most : n;
    }
    public const float WALL_STEP = 1.45f;
}
}
