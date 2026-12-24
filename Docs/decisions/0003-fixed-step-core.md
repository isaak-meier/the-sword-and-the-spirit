# 3. Keep the rules separate from Unity, in fixed steps

**Date:** 2026-12-23. **Status:** accepted

The fight runs in its own C# assembly at 120 steps a second. Reasons: the same feel at any frame rate, exact tests, and a path to online play.

**Cost:** the rules cannot use Unity's physics. That is fine for swords, but the mage's environment spells may push on it.
