# FruitJam Pack — Workspace Rules

## 1. Tool & Quota Guardrails
- **NEVER call the `image-generator` subagent.** When the user needs images or sprites, only provide clean, copy-pasteable English prompts tailored to the project's art style.
- **NEVER call the `browser` subagent** unless the user explicitly asks to browse or test in a browser.

## 2. Project Context & Art Consistency
- Read `PROJECT_CONTEXT.md` at the repo root when starting a new session to align on architecture, scripts, and remaining tasks.
- **Art Style:** Cozy artisan jam bakery, warm hand-painted 2D with clean dark brown outlines (`#4A2B18`).
- **Mascot Identity:** Always **golden-yellow honey bear** (`#F2B429` fur, small hair tuft, pink inner ears, cream muzzle, white t-shirt + warm yellow overalls with 2 white buttons) — never brown bear.

## 3. Unity UI & Animation Preferences
- Prefer simple, clean, Inspector-tunable solutions over overly complex setups (e.g., 1-Image pose-swap instead of multi-limb cutout rigging for small UI avatars).
- When building UI animations, include simple Edit Mode preview controls in the Inspector when helpful.
- Keep `FxLayer` (`fxLayerRect`) at the bottom of `GameplaySafeContainer` so dragged trays, hopping jars, and packing baskets are never hidden behind `Table_4x4Prefab`.

## 4. Communication
- Respond concisely in **Vietnamese** with direct, actionable steps.
