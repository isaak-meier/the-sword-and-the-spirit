// The mage: she floats high above the arena, looks down on the whole fight, and casts from her spell book.
// Stars do damage, stones change the arena, spirits fight on their own.
namespace SwordAndSpirit.Core
{
public struct Star { public bool on; public bool big; public float power; public bool high; public V from; public V to; public float t; public float time; } // high = thrown at the other mage
public struct Spirit { public bool on; public V at; public V v; public float age; public float rest; public float turn; }

public partial class Sim
{
    public const int STAR = 0; public const int STONE = 1; public const int SPIRIT = 2; public const int SPELLS = 3;
    public const float STONE_R = 0.62f; public const float STONE_H = 3.1f; public const float RISE = 0.22f; public const float CAST_LEAD = 0.20f;

    public bool mageMode = false;             // true = you are the mage
    public float mageX = 0.0f; public float mageY = 13.0f; public float mageZ = -11.0f; public float mageVX = 0.0f; public float mageVY = 0.0f; public float mageVZ = 0.0f;
    public float mageYaw = 0.0f; public float magePitch = 42.0f; float mageWasX = 0.0f, mageWasY = 13.0f, mageWasZ = -11.0f; float hover = 0.0f;
    public int spell = STAR; public float spellT = 9.0f;                      // the open page, and seconds since it was turned
    public int castKind = STAR; public float castT = 9.0f; bool castDue = false; // the gesture playing now
    public float[] ready = new float[SPELLS];                                 // seconds until each spell can be cast again
    public float spotX = 0.0f; public float spotZ = 0.0f; public V starSpot; float dueX = 0.0f, dueY = 0.0f, dueZ = 0.0f; // where she is pointing
    public Star[] stars = new Star[6]; public Spirit[] spirits = new Spirit[3];
    public V blast; public V rise; public V bonk;                             // where the last of each happened, for effects
    public float swoop = 1.0f; float fromX, fromY, fromZ, fromYaw, fromPitch, fromFov; // the camera flying between the two
    public float lookYaw = 0.0f; public float lookPitch = 0.0f;               // the camera angle to draw with, whoever is playing
    Controls mageHeld = new Controls();

    public float SpellEvery(int k) { if (k == STONE) { return stone_every; } if (k == SPIRIT) { return spirit_every; } return star_every; }

    public void SwapTo(bool mage)
    {
        fromX = eyeX; fromY = eyeY; fromZ = eyeZ; fromYaw = lookYaw; fromPitch = lookPitch; fromFov = fov;
        if (mage && mageY < 1.0f && downT <= 0.0f) { mageY = mage_height; }
        mageMode = mage; swoop = 0.0f; drawing = false; events = events | EV_SWAP;
        if (mage) { mageYaw = Deg(M.Atan2(x - mageX, z - mageZ)); float dx = x - mageX; float dz = z - mageZ; magePitch = Clamp(Deg(M.Atan2(mageY, M.Sqrt(dx * dx + dz * dz))), 15.0f, 70.0f); } // she looks at him first
    }

    Controls MageInput(Controls c, float dt)
    {
        Controls h = mageHeld; h.moveX = 0.0f; h.moveY = 0.0f; h.jumpHeld = false; h.sink = false; h.block = false; h.lightHeld = false; h.thrustHeld = false; h.unchainHeld = false; if (!Played()) { h.chain = false; h.chainPage = 0; h.chainCard = 0; h.unchain = false; h.light = false; h.heavy = false; h.thrust = false; h.card = 0; h.cardStep = 0; h.cardOn = 0; holding = false; return h; }
        if (holding && Card() == PILLAR) { holdHigh = holdHigh + c.lookY * pillar_sens; c.lookY = 0.0f; c.lookX = 0.0f; } // while she shapes a pillar, looking up makes it taller
        h.lightHeld = c.lightHeld; h.heavy = h.heavy || c.heavy; h.thrust = h.thrust || c.thrust; h.thrustHeld = c.thrustHeld; if (c.card > 0) { h.card = c.card; } if (c.cardStep != 0) { h.cardStep = c.cardStep; } if (c.cardOn != 0) { h.cardOn = c.cardOn; } h.chain = h.chain || c.chain; if (c.chainPage > 0) { h.chainPage = c.chainPage; } if (c.chainCard > 0) { h.chainCard = c.chainCard; } h.unchain = h.unchain || c.unchain; h.unchainHeld = c.unchainHeld;
        if (Inside()) { PointInside(c.lookX, c.lookY, c.pad, dt); c.lookX = 0.0f; c.lookY = 0.0f; h.chain = false; h.chainPage = 0; h.chainCard = 0; h.unchain = false; h.heavy = false; h.thrust = false; h.thrustHeld = false; h.lightHeld = false; h.card = 0; h.cardStep = 0; h.cardOn = 0; h.light = h.light || c.light; return h; }
        mageYaw = Wrap(mageYaw + c.lookX); magePitch = Clamp(magePitch - c.lookY, -60.0f, 86.0f);
        h.moveX = c.moveX; h.moveY = c.moveY; h.jumpHeld = c.jumpHeld; h.jump = h.jump || c.jump; h.sink = c.sink; h.block = c.block; h.light = h.light || c.light; if (c.spell > 0) { h.spell = c.spell; }
        return h;
    }

    public void StepMage(Controls c, float dt)
    {
        mageWasX = mageX; mageWasY = mageY; mageWasZ = mageZ; hover = hover + dt; castT = castT + dt; spellT = spellT + dt;
        for (int i = 0; i < SPELLS; i++) { ready[i] = M.Max(0.0f, ready[i] - dt); }

        if (downT > 0.0f) { c = new Controls(); } bool away = Inside(); if (away) { c = StepDive(c, dt); }
        if (Flies())
        {
            if (downT > 0.0f) { mageStands = false; sit = 0.0f; diving = false; float slow = 1.0f - M.Exp(-3.5f * dt); mageVX = mageVX - mageVX * slow; mageVZ = mageVZ - mageVZ * slow; mageX = mageX + mageVX * dt; mageZ = mageZ + mageVZ * dt; StepFall(dt); } else if (!away) { StepFlight(c, dt); } else { mageStands = false; sit = 0.0f; diving = false; }
            StepWard(c, dt);
        }
        else { Drift(c, away, dt); }

        PointAt(); if (Magic()) { StepMana(dt); StepMark(Played() ? c : new Controls(), dt); StepMagic(dt); }
        if (Played() && Magic()) { orderT = orderT + dt; if (c.heavy) { Order(); } StepCards(ref c, dt); }
        else if (Played() || mageDriven)
        {
            if (c.spell > 0 && c.spell <= SPELLS && c.spell - 1 != spell) { spell = c.spell - 1; spellT = 0.0f; events = events | EV_PAGE; }
            if (c.light && !warding && downT <= 0.0f && ready[spell] <= 0.0f && !castDue && (!Magic() || mana >= Cost(spell == SPIRIT ? SWORDMAN : spell))) { if (Magic()) { mana = mana - Cost(spell == SPIRIT ? SWORDMAN : spell); duePower = 1.0f; } castKind = spell; castT = 0.0f; castDue = true; if (spell == STAR) { dueX = starSpot.x; dueY = starSpot.y; dueZ = starSpot.z; } else { dueX = spotX; dueY = 0.0f; dueZ = spotZ; if (spell == STONE) { MakeRoom(ref dueX, ref dueZ); } } dueMage = aimMage && spell == STAR; ready[spell] = SpellEvery(spell); events = events | EV_CAST; }
        }
        if (castDue && castT >= Lead() + (castKind == STONE ? spellTell : 0.0f)) { castDue = false; Release(); } // the spell leaves when the gesture lands
        StepStars(dt); StepStones(dt); StepArrows(dt); StepSpirits(dt); StepFoes(dt);
    }

    // The old way, without any weight: slow to start, slow to stop. fly = 0
    void Drift(Controls c, bool away, float dt)
    {
        float r = Rad(mageYaw); float mag = M.Max(1.0f, M.Sqrt(c.moveX * c.moveX + c.moveY * c.moveY)); float sx = c.moveX / mag; float sy = c.moveY / mag;
        float tx = (sx * M.Cos(r) + sy * M.Sin(r)) * mage_speed; float tz = (sy * M.Cos(r) - sx * M.Sin(r)) * mage_speed; float ty = ((c.jumpHeld ? 1.0f : 0.0f) - (c.sink ? 1.0f : 0.0f)) * mage_speed * 0.6f;
        float k = 1.0f - M.Exp(-3.5f * dt); mageVX = mageVX + (tx - mageVX) * k; mageVY = mageVY + (ty - mageVY) * k; mageVZ = mageVZ + (tz - mageVZ) * k;
        mageX = mageX + mageVX * dt; mageZ = mageZ + mageVZ * dt; if (!away) { StepFall(dt); } StepWard(c, dt);
        float out_ = M.Sqrt(mageX * mageX + mageZ * mageZ); float most = ARENA_R + 2.0f; if (out_ > most) { mageX = mageX * most / out_; mageZ = mageZ * most / out_; }
    }

    // Where her finger points on the arena floor
    void PointAt()
    {
        float cy = Rad(mageYaw); float cp = Rad(M.Max(magePitch, 6.0f)); float far = mageY / M.Sin(cp) * M.Cos(cp);
        spotX = mageX + M.Sin(cy) * far; spotZ = mageZ + M.Cos(cy) * far; float d = M.Sqrt(spotX * spotX + spotZ * spotZ); float most = ARENA_R - 1.0f;
        if (d > most) { spotX = spotX * most / d; spotZ = spotZ * most / d; }
        // A star also lands on a square top, and on a swordsman who stands up there
        starSpot = Vec(spotX, 0.0f, spotZ); aimMage = false; float hx = M.Sin(cy); float hz = M.Cos(cy); float drop = M.Sin(Rad(magePitch)) / M.Max(0.05f, M.Cos(Rad(magePitch)));
        for (int i = 0; i < stones.Length; i++)
        {
            float top = StoneTop(i); if (top < 0.3f || top <= starSpot.y || mageY < top + 0.3f || drop < 0.03f || !Square(i)) { continue; }
            float away = (mageY - top) / drop; if (OnTop(i, mageX + hx * away, mageZ + hz * away)) { starSpot = Vec(mageX + hx * away, top, mageZ + hz * away); }
        }
        if (rival == null) { return; }
        if (rival.under > 1.4f && !rival.fallen) { V at = Sub(Vec(rival.x, rival.y + 0.9f, rival.z), Vec(mageX, mageY, mageZ)); float q = Rad(magePitch); if (Dot(Norm(at), Vec(hx * M.Cos(q), -M.Sin(q), hz * M.Cos(q))) > 0.996f) { starSpot = Vec(rival.x, rival.under, rival.z); } }
        if (!rival.MageHere() || rival.downT > 0.0f) { return; } // close to the other mage: the star goes to her
        float p = Rad(magePitch); V to = Sub(Vec(rival.mageX, rival.mageY - 0.6f, rival.mageZ), Vec(mageX, mageY, mageZ)); aimMage = Dot(Norm(to), Vec(M.Sin(cy) * M.Cos(p), -M.Sin(p), M.Cos(cy) * M.Cos(p))) > 0.9965f;
    }

    void Release()
    {
        if (castKind >= SPELLS) { ReleaseCard(); return; }
        if (castKind == STAR)
        {
            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i].on) { continue; }
                V from = MageHand(); V to = Vec(dueX, dueY + 0.15f, dueZ); float slow = spellTell; if (dueMage && rival != null) { float early = 0.45f * (0.16f + Len(Sub(Vec(rival.mageX, rival.mageY, rival.mageZ), from)) * 0.016f + spellTell); to = Vec(rival.mageX + rival.mageVX * early, rival.mageY - 0.6f + rival.mageVY * early, rival.mageZ + rival.mageVZ * early); } stars[i].on = true; stars[i].big = false; stars[i].power = Magic() ? duePower : 1.0f; stars[i].high = dueMage; stars[i].from = from; stars[i].to = to; stars[i].t = 0.0f; stars[i].time = 0.16f + Len(Sub(to, from)) * 0.016f + slow; return;
            }
            return;
        }
        if (castKind == STONE)
        {
            Raise(dueX, dueZ); rise = Vec(dueX, 0.0f, dueZ); events = events | EV_RISE; AddShake(0.25f);
            if (rival != null) { float ex = rival.x - dueX; float ez = rival.z - dueZ; if (ex * ex + ez * ez < 1.3f && rival.y < 0.6f) { rival.Toss(stone_damage); } }
            float px = x - dueX; float pz = z - dueZ;
            if (px * px + pz * pz < 1.1f && y < 0.6f && !Untouchable()) { ClearQueue(); blocking = false; charging = false; charge = 0.0f; Enter(MOVE); vy = stone_launch; y = 0.02f; super = true; jumping = false; airT = coyote + 1.0f; events = events | EV_LAUNCH; } // up he goes
            if (BagOn()) { Push(dueX, dueZ, 1.8f, 9.0f); } BlastFoes(Vec(dueX, 0.5f, dueZ), 1.4f, 12.0f);
            return;
        }
        if (rival != null) { if (Magic()) { SummonMinion(1 + (int)(CardRoll() * 2.9999f), dueX, dueZ, 1.0f); } else { Summon(dueX, dueZ); } return; }
        int oldest = 0; for (int i = 0; i < spirits.Length; i++) { if (!spirits[i].on) { oldest = i; break; } if (spirits[i].age > spirits[oldest].age) { oldest = i; } }
        Spirit s = new Spirit(); s.on = true; s.at = Vec(dueX, 0.0f, dueZ); s.v = Vec(0.0f, 4.0f, 0.0f); s.rest = 0.5f; spirits[oldest] = s; bonk = s.at; events = events | EV_SPIRIT;
    }

    public V MageHand() { float r = Rad(mageYaw); return Vec(mageX + M.Cos(r) * 0.25f + M.Sin(r) * 0.6f, mageY - 0.25f, mageZ - M.Sin(r) * 0.25f + M.Cos(r) * 0.6f); }

    // Shoves the sandbag away from a point. Returns how strongly it was caught, 0..1.
    float Push(float cx, float cz, float radius, float force)
    {
        float dx = bagX - cx; float dz = bagZ - cz; float d = M.Sqrt(dx * dx + dz * dz); float gap = M.Max(0.0f, d - BAG_R); if (gap > radius) { return 0.0f; }
        float k = 1.0f - 0.6f * gap / radius; if (d < 0.05f) { dx = M.Sin(Rad(mageYaw)); dz = M.Cos(Rad(mageYaw)); d = 1.0f; }
        bagVX = bagVX + dx / d * force * k; bagVZ = bagVZ + dz / d * force * k; bagSquash = M.Max(bagSquash, 0.6f * k); if (bagState != 0) { bagState = 0; bagT = 0.0f; } return k;
    }

    void StepStars(float dt)
    {
        for (int i = 0; i < stars.Length; i++)
        {
            if (!stars[i].on) { continue; }
            V was = StarAt(i); stars[i].t = stars[i].t + dt; V met; int wind; if (!stars[i].high && rival != null && rival.Shelters(was, StarAt(i), out met, out wind))
            {
                rival.Buffet(wind, stars[i].big ? 70.0f : 24.0f, met); stars[i].on = false; blast = met; events = events | EV_BLAST; if (stars[i].big) { AddShake(0.6f); } BlastFoes(met, 1.5f, stars[i].big ? comet_damage : star_damage); continue; // it bursts on the wind
            }
            if (stars[i].t < stars[i].time) { continue; }
            stars[i].on = false; blast = stars[i].to; if (stars[i].high) { StarOnMage(blast); continue; } events = events | EV_BLAST; float wide = stars[i].big ? comet_radius : star_radius; float hurt = (stars[i].big ? comet_damage : star_damage) * (stars[i].power > 0.0f ? stars[i].power : 1.0f); BlastFoes(blast, wide, hurt); if (BlastRival(blast, wide, hurt, stars[i].big)) { events = events | EV_STARHIT; } float hit = BagOn() ? Push(blast.x, blast.z, wide, hurt * 0.55f) : 0.0f; if (stars[i].big) { AddShake(0.9f); Tell(NOTE_QUAKE, blast, Vec(0.0f, 1.0f, 0.0f), 1.0f, false); }
            if (hit > 0.0f) { Count(Vec(bagX, 2.2f, bagZ), hurt * hit, false); events = events | EV_STARHIT; totalDamage = totalDamage + hurt * hit; combo = combo + 1; comboT = 0.0f; }
            if (mageMode) { AddShake(0.25f); } else { AddShake(0.45f); }
        }
    }

    void StarOnMage(V at)
    {
        events = events | EV_BLAST; if (rival == null) { return; } V d = Sub(Vec(rival.mageX, rival.mageY - 0.6f, rival.mageZ), at); float l = Len(d); if (l > 1.7f) { return; }
        events = events | EV_STARHIT; rival.wardSpot = at; rival.MageStruck(Mul(Norm(d), 4.0f));
    }

    public V StarAt(int i)
    {
        Star s = stars[i]; float k = Clamp(s.t / s.time, 0.0f, 1.0f); V p = Mid(s.from, s.to, k * (0.35f + 0.65f * k)); p.y = p.y + M.Sin(Pi * k) * 1.1f; return p;
    }

    // Spirits hop to the sandbag and headbutt it
    void StepSpirits(float dt)
    {
        for (int i = 0; i < spirits.Length; i++)
        {
            Spirit s = spirits[i]; if (!s.on) { continue; }
            s.age = s.age + dt; s.rest = s.rest - dt; if (s.age > spirit_life) { s.on = false; spirits[i] = s; bonk = s.at; events = events | EV_BONK; continue; }
            float goX = bagX; float goZ = bagZ; int prey = NearestFoe(s.at, 9.0f); if (prey >= 0) { goX = foes[prey].at.x; goZ = foes[prey].at.z; } float wide = prey >= 0 ? 0.24f : BAG_R;
            float dx = goX - s.at.x; float dz = goZ - s.at.z; float d = M.Max(0.01f, M.Sqrt(dx * dx + dz * dz)); s.turn = TurnTo(s.turn, Deg(M.Atan2(dx, dz)), 420.0f * dt);
            if (s.at.y <= 0.0f && s.rest <= 0.0f)
            {
                float go = 3.4f; float up = 2.6f; if (d < 1.9f) { go = 6.5f; up = 3.2f; } // close enough: throw yourself at it
                float curve = 0.35f * M.Sin(s.age * 3.0f + (float)i * 2.1f); s.v = Vec((dx + dz * curve) / d * go, up, (dz - dx * curve) / d * go); s.rest = 0.12f;
            }
            bool flying = s.at.y > 0.0f; s.v.y = s.v.y - 17.0f * dt; s.at = Add(s.at, Mul(s.v, dt));
            if (s.at.y < 0.0f) { s.at.y = 0.0f; s.v = Vec(0.0f, 0.0f, 0.0f); if (flying) { s.rest = M.Max(s.rest, 0.08f); } }
            if (d < wide + 0.34f && s.at.y > 0.02f && s.rest < 0.1f)
            {
                if (prey >= 0) { HurtFoe(prey, spirit_damage * 2.5f, dx / d * 4.0f, dz / d * 4.0f); }
                else { bagVX = bagVX + dx / d * 3.2f; bagVZ = bagVZ + dz / d * 3.2f; bagSquash = M.Max(bagSquash, 0.35f); totalDamage = totalDamage + spirit_damage; if (bagState == 1) { bagState = 0; bagT = 0.0f; } }
                s.v = Vec(-dx / d * 3.6f, 3.4f, -dz / d * 3.6f); s.rest = 0.75f; bonk = Vec(s.at.x + dx / d * 0.3f, s.at.y + 0.4f, s.at.z + dz / d * 0.3f); events = events | EV_BONK;
            }
            for (int j = 0; j < spirits.Length; j++) // give each other room
            {
                if (j == i || !spirits[j].on) { continue; } float ex = s.at.x - spirits[j].at.x; float ez = s.at.z - spirits[j].at.z; float e = M.Sqrt(ex * ex + ez * ez); if (e < 0.6f && e > 0.01f) { s.at.x = s.at.x + ex / e * dt; s.at.z = s.at.z + ez / e * dt; }
            }
            spirits[i] = s;
        }
    }

    // First person. Swapping flies the camera from one pair of eyes to the other.
    void MageCamera(float dt)
    {
        punch = mageMode ? 0.0f : punch; lookYaw = camYaw; lookPitch = M.Min(camPitch + tilt, 72.0f);
        if (mageMode)
        {
            Eye e = HerEye(1.0f); eyeX = e.x; eyeY = e.y; eyeZ = e.z; lookYaw = e.yaw; lookPitch = e.pitch; fov = e.fov; eyeRoll = e.roll;
        }
        if (swoop >= 1.0f) { return; }
        swoop = M.Min(1.0f, swoop + dt / 0.55f); float k = swoop * swoop * (3.0f - 2.0f * swoop); k = k * k * (3.0f - 2.0f * k);
        eyeX = fromX + (eyeX - fromX) * k; eyeY = fromY + (eyeY - fromY) * k; eyeZ = fromZ + (eyeZ - fromZ) * k; lookYaw = Wrap(fromYaw + Wrap(lookYaw - fromYaw) * k); lookPitch = fromPitch + (lookPitch - fromPitch) * k;
        fov = fromFov + (fov - fromFov) * k + 10.0f * M.Sin(Pi * k);
    }
}
}
