// The mage's cards: three pages of spells and what they cost. She picks one and casts it as often as her mana lasts.
namespace SwordAndSpirit.Core
{
public partial class Sim
{
    public const int LANCE = 3, COMET = 4, PILLAR = 5, WALL = 6, QUAKE = 7, BOULDER = 8, SWORDMAN = 9, BOWMAN = 10, BIRD = 11, SAND = 12, GALE = 13, KINDS = 14; // star, stone and spirit are 0 to 2
    public static readonly int[][] Pages = { new[] { STAR, LANCE, COMET }, new[] { PILLAR, WALL, QUAKE, BOULDER, SAND, GALE }, new[] { SWORDMAN, BOWMAN, BIRD } };
    public static int PageOf(int kind) { return kind < SPELLS ? kind : kind <= COMET ? 0 : kind <= BOULDER || kind >= SAND ? 1 : 2; }
    public const int NOTE_DRY = 30, NOTE_CARD = 31, NOTE_MANA = 32, NOTE_BLINK = 33, NOTE_SNARED = 34, NOTE_ORDER = 35, NOTE_MARK = 36, NOTE_TRAP = 37, NOTE_LANCE = 38, NOTE_QUAKE = 39, NOTE_BOLT = 40, NOTE_CHAIN = 41, NOTE_UNCHAIN = 42;

    public float mana = 60.0f;
    public int[] picked = new int[3];                                                  // the card she last used on each page. The open page is spell
    public float pickT = 9.0f; public float dryT = 9.0f;                                // seconds since she picked another card, and since she lacked mana
    public bool holding = false; public float holdHigh = STONE_H; public float holdX = 0.0f; public float holdZ = 0.0f; // a pillar or a wall being shaped
    float coolT = 0.0f; float duePower = 1.0f; float dueHigh = STONE_H; float dueEndX = 0.0f; float dueEndZ = 0.0f; uint cardDice = 4242u;

    public bool Magic() { return Rules(); }
    float CardRoll() { cardDice = unchecked(cardDice * 1664525u + 1013904223u); return (cardDice >> 8) / 16777216.0f; }

    // The chain: cards she has pulled out of the book already, waiting in the air. The first in is the first out. They are paid for when they leave
    public const int CHAIN = 12;
    public int[] waiting = new int[CHAIN]; public int chainCount = 0; public int chainCast = 0; public float chainT = 9.0f; // chainCast = how many have ever left it. chainT = seconds since it last changed
    public bool fromChain = false; bool running = false; float wishT = 0.0f; float clearT = 0.0f;           // fromChain = the card in the air came from it. running = the button is still down, so the next one follows
    public int ChainMost() { return (int)Clamp(chain_most, 1.0f, (float)CHAIN); }
    public float ChainCost() { float all = 0.0f; for (int i = 0; i < chainCount; i++) { all = all + Cost(waiting[i]); } return all; }
    public float Lead() { return fromChain ? 0.10f : CAST_LEAD; }

    // The card she chose in the book, and the one she would cast now
    public int Chosen() { return Pages[spell][picked[spell]]; }
    public int Card() { return chainCount > 0 ? waiting[0] : Chosen(); }

    // What a card costs at the least. A taller pillar and a longer wall cost more: see Price
    public float Cost(int kind)
    {
        if (kind == STAR) { return star_mana; } if (kind == LANCE) { return lance_mana; } if (kind == COMET) { return comet_mana; } if (kind == PILLAR || kind == STONE) { return pillar_mana; } if (kind == WALL) { return wall_mana * 2.0f; }
        if (kind == SAND) { return sand_mana; } if (kind == GALE) { return gale_mana; } if (kind == QUAKE) { return quake_mana; } if (kind == BOULDER) { return boulder_mana; } if (kind == SWORDMAN) { return swordman_mana; } if (kind == BOWMAN) { return bowman_mana; } return bird_mana;
    }
    public float Price() { int k = Card(); if (!holding) { return Cost(k); } return k == PILLAR ? pillar_mana + M.Max(0.0f, holdHigh - STONE_H) * pillar_more : WallStones() * wall_mana; }

    void ClearCards() { ClearGround(); mana = mana_start; holding = false; coolT = 0.0f; pickT = 9.0f; dryT = 9.0f; duePower = 1.0f; chainCount = 0; chainT = 9.0f; fromChain = false; running = false; wishT = 0.0f; clearT = 0.0f; }

    void Dry() { if (dryT > 0.25f) { dryT = 0.0f; Tell(NOTE_DRY, MageHand(), Vec(0.0f, 1.0f, 0.0f), 0.0f, false); } }
    void OpenPage(int page) { if (page != spell) { spell = page; spellT = 0.0f; events = events | EV_PAGE; } }

    void StepCards(ref Controls c, float dt)
    {
        coolT = coolT - dt; pickT = pickT + dt; dryT = dryT + dt; if (c.card > 0) { PickPage(c.card - 1); } if (c.cardStep != 0) { PickNext(c.cardStep); } if (c.cardOn != 0) { int n = Pages[spell].Length; picked[spell] = (picked[spell] + c.cardOn + n) % n; Picked(spell); } StepChain(c, dt); int k = Card(); wishT = c.light ? 0.18f : wishT - dt; if (!c.lightHeld) { running = false; } // a click a little early still counts
        if (boulder.on && c.light && chainCount == 0) { BreakBoulder(); return; } // a click sets it down hard
        if (warding || c.block || downT > 0.0f) { holding = false; running = false; wishT = 0.0f; return; }
        if (holding)
        {
            holdHigh = Clamp(holdHigh, 0.8f, M.Min(pillar_most, STONE_H + M.Max(0.0f, mana - pillar_mana) / M.Max(0.1f, pillar_more))); if (c.lightHeld) { return; }
            holding = false; if (k == PILLAR) { Spend(k, pillar_mana + M.Max(0.0f, holdHigh - STONE_H) * pillar_more); } else { wallDue = WallStones(); Spend(k, wallDue * wall_mana); } return;
        }
        bool next = running && chainCount > 0; if (!(wishT > 0.0f || next) || castDue || coolT > 0.0f) { return; } bool fresh = wishT > 0.0f; wishT = 0.0f; if (mana < Cost(k)) { running = false; Dry(); return; }
        if (k == PILLAR || k == WALL) { holdX = spotX; holdZ = spotZ; holdHigh = STONE_H; if (k == PILLAR) { MakeRoom(ref holdX, ref holdZ); } if (c.lightHeld && fresh) { holding = true; return; } wallDue = 2; } // running through a chain she does not stop to shape them
        Spend(k, Cost(k));
    }

    void StepChain(Controls c, float dt)
    {
        chainT = chainT + dt; if (c.chainPage > 0 && c.chainPage <= Pages.Length) { pickT = 0.0f; OpenPage(c.chainPage - 1); }
        if (c.chainCard > 0 && c.chainCard <= Pages[spell].Length) { picked[spell] = c.chainCard - 1; pickT = 0.0f; AddChosen(); } else if (c.chain) { AddChosen(); }
        if (c.unchain && chainCount > 0) { chainCount = chainCount - 1; Loosened(); } clearT = c.unchainHeld ? clearT + dt : 0.0f; if (clearT > 0.40f && chainCount > 0) { chainCount = 0; Loosened(); }
    }
    void AddChosen()
    {
        if (chainCount >= ChainMost()) { Tell(NOTE_UNCHAIN, MageHand(), Vec(0.0f, 1.0f, 0.0f), 1.0f, false); return; } if (holding && chainCount == 0) { holding = false; } // it was shaping a card that now has to wait
        waiting[chainCount] = Chosen(); chainCount = chainCount + 1; chainT = 0.0f; Tell(NOTE_CHAIN, MageHand(), Vec(0.0f, 1.0f, 0.0f), (float)chainCount, false);
    }
    void Loosened() { chainT = 0.0f; if (chainCount == 0) { holding = false; running = false; } Tell(NOTE_UNCHAIN, MageHand(), Vec(0.0f, 1.0f, 0.0f), 0.0f, false); }

    void Spend(int kind, float cost)
    {
        fromChain = chainCount > 0; if (fromChain) { for (int i = 1; i < chainCount; i++) { waiting[i - 1] = waiting[i]; } chainCount = chainCount - 1; chainCast = chainCast + 1; chainT = 0.0f; running = true; } mana = M.Max(0.0f, mana - cost); castKind = kind; castT = 0.0f; castDue = true; coolT = fromChain ? chain_every : card_every; duePower = 1.0f; dueMage = aimMage && kind == STAR; dueHigh = holdHigh; dueYaw = mageYaw;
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
    void Picked(int page) { if (chainCount == 0) { holding = false; } pickT = 0.0f; OpenPage(page); Tell(NOTE_CARD, MageHand(), Vec(0.0f, 1.0f, 0.0f), M.Min(1.5f, picked[page] / 3.0f), false); }

    // How many stones the wall she is drawing has
    public int WallStones()
    {
        float dx = spotX - holdX; float dz = spotZ - holdZ; int n = 1 + (int)(M.Sqrt(dx * dx + dz * dz) / WALL_STEP + 0.5f); int most = (int)M.Min(OURS - 2, mana / M.Max(0.1f, wall_mana)); return n < 1 ? 1 : n > most ? most : n;
    }
    public const float WALL_STEP = 1.45f;
}
}
