// The mage's cards: three pages of spells and what they cost. She picks one and casts it as often as her mana lasts.
namespace SwordAndSpirit.Core
{
public partial class Sim
{
    public const int LANCE = 3, COMET = 4, PILLAR = 5, WALL = 6, QUAKE = 7, BOULDER = 8, SWORDMAN = 9, BOWMAN = 10, BIRD = 11, KINDS = 12; // star, stone and spirit are 0 to 2
    public static readonly int[][] Pages = { new[] { STAR, LANCE, COMET }, new[] { PILLAR, WALL, QUAKE, BOULDER }, new[] { SWORDMAN, BOWMAN, BIRD } };
    public static int PageOf(int kind) { return kind < SPELLS ? kind : kind <= COMET ? 0 : kind <= BOULDER ? 1 : 2; }
    public const int NOTE_DRY = 30, NOTE_CARD = 31, NOTE_MANA = 32, NOTE_BLINK = 33, NOTE_SNARED = 34, NOTE_ORDER = 35, NOTE_MARK = 36, NOTE_TRAP = 37, NOTE_LANCE = 38, NOTE_QUAKE = 39, NOTE_BOLT = 40;

    public float mana = 60.0f;
    public int[] picked = new int[3];                                                  // the card she last used on each page. The open page is spell
    public float pickT = 9.0f; public float dryT = 9.0f;                                // seconds since she picked another card, and since she lacked mana
    public bool holding = false; public float holdHigh = STONE_H; public float holdX = 0.0f; public float holdZ = 0.0f; // a pillar or a wall being shaped
    float coolT = 0.0f; float duePower = 1.0f; float dueHigh = STONE_H; float dueEndX = 0.0f; float dueEndZ = 0.0f; uint cardDice = 4242u;

    public bool Magic() { return Rules(); }
    float CardRoll() { cardDice = unchecked(cardDice * 1664525u + 1013904223u); return (cardDice >> 8) / 16777216.0f; }

    // The card she would cast now
    public int Card() { return Pages[spell][picked[spell]]; }

    // What a card costs at the least. A taller pillar and a longer wall cost more: see Price
    public float Cost(int kind)
    {
        if (kind == STAR) { return star_mana; } if (kind == LANCE) { return lance_mana; } if (kind == COMET) { return comet_mana; } if (kind == PILLAR || kind == STONE) { return pillar_mana; } if (kind == WALL) { return wall_mana * 2.0f; }
        if (kind == QUAKE) { return quake_mana; } if (kind == BOULDER) { return boulder_mana; } if (kind == SWORDMAN) { return swordman_mana; } if (kind == BOWMAN) { return bowman_mana; } return bird_mana;
    }
    public float Price() { int k = Card(); if (!holding) { return Cost(k); } return k == PILLAR ? pillar_mana + M.Max(0.0f, holdHigh - STONE_H) * pillar_more : WallStones() * wall_mana; }

    void ClearCards() { mana = mana_start; holding = false; coolT = 0.0f; pickT = 9.0f; dryT = 9.0f; duePower = 1.0f; }

    void Dry() { if (dryT > 0.25f) { dryT = 0.0f; Tell(NOTE_DRY, MageHand(), Vec(0.0f, 1.0f, 0.0f), 0.0f, false); } }
    void OpenPage(int page) { if (page != spell) { spell = page; spellT = 0.0f; events = events | EV_PAGE; } }

    void StepCards(ref Controls c, float dt)
    {
        coolT = coolT - dt; pickT = pickT + dt; dryT = dryT + dt; if (c.card > 0) { PickPage(c.card - 1); } if (c.cardStep != 0) { PickNext(c.cardStep); } if (c.cardOn != 0) { int n = Pages[spell].Length; picked[spell] = (picked[spell] + c.cardOn + n) % n; Picked(spell); } int k = Card();
        if (boulder.on && c.light) { BreakBoulder(); return; } // a click sets it down hard
        if (warding || c.block || downT > 0.0f) { holding = false; return; }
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
        mana = M.Max(0.0f, mana - cost); castKind = kind; castT = 0.0f; castDue = true; coolT = card_every; duePower = 1.0f; dueMage = aimMage && kind == STAR; dueHigh = holdHigh;
        if (kind <= STAR || kind == LANCE || kind == COMET) { dueX = starSpot.x; dueY = starSpot.y; dueZ = starSpot.z; } else if (kind == PILLAR || kind == WALL) { dueX = holdX; dueY = 0.0f; dueZ = holdZ; dueEndX = spotX; dueEndZ = spotZ; } else { dueX = spotX; dueY = 0.0f; dueZ = spotZ; }
        events = events | EV_CAST;
    }

    // Opens a page at the card she last used there. On a page that is open already: the next card on it
    void PickPage(int page)
    {
        if (page < 0 || page >= Pages.Length) { return; } if (page == spell) { picked[page] = (picked[page] + 1) % Pages[page].Length; } Picked(page);
    }

    // Through all of the cards, one by one
    void PickNext(int step)
    {
        int page = spell; int at = picked[page] + step; if (at >= Pages[page].Length) { page = (page + 1) % Pages.Length; at = 0; } else if (at < 0) { page = (page + Pages.Length - 1) % Pages.Length; at = Pages[page].Length - 1; } picked[page] = at; Picked(page);
    }
    void Picked(int page) { holding = false; pickT = 0.0f; OpenPage(page); Tell(NOTE_CARD, MageHand(), Vec(0.0f, 1.0f, 0.0f), picked[page] / 3.0f, false); }

    // How many stones the wall she is drawing has
    public int WallStones()
    {
        float dx = spotX - holdX; float dz = spotZ - holdZ; int n = 1 + (int)(M.Sqrt(dx * dx + dz * dz) / WALL_STEP + 0.5f); int most = (int)M.Min(OURS - 2, mana / M.Max(0.1f, wall_mana)); return n < 1 ? 1 : n > most ? most : n;
    }
    public const float WALL_STEP = 1.45f;
}
}
