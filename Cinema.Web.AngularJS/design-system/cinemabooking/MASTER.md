# CinemaBooking Design System — MASTER Specification

> Built by combining the installed **`ui-ux-pro-max`**, **`frontend-design`**, and **`design-system`** skills for the **CinemaBooking AngularJS Frontend** (`Cinema.Web.AngularJS`).

---

## 1. Aesthetic Direction: "Velvet Marquee"

- **Theme Polarity:** Dark-first Cinema & Theater Experience (calibrated for long booking sessions and dimmed auditorium kiosks without eye strain).
- **Emotional Tone:** Premium cinema marquee atmosphere paired with sharp operational clarity for Staff check-in and Manager/Admin dashboards.
- **Anti-Patterns Avoided:**
  - No emojis used as structural UI icons — all icons are crisp 24px inline SVGs (`stroke-width: 1.75`).
  - No generic purple-gradient AI templates or washed-out low-contrast text.
  - No hardcoded hex values inside component CSS — all colors flow through the 3-layer token system in `css/tokens.css`.

---

## 2. Three-Layer Token Architecture (`css/tokens.css`)

### Layer 1 — Primitive Tokens
Grounded in `ui-ux-pro-max` **Theater/Cinema (Row 77)** and **Video Streaming/OTT (Row 46)**:

| Token | Value | Role |
|---|---|---|
| `--raw-obsidian-950` | `#0B0D17` | Deep theater room canvas |
| `--raw-night-900` | `#0F0F23` | Primary background surface |
| `--raw-velvet-800` | `#181A2E` | Elevated cards & panels |
| `--raw-velvet-700` | `#232642` | Interactive controls & muted fills |
| `--raw-indigo-900` | `#1E1B4B` | Theatrical hero gradient anchor |
| `--raw-indigo-700` | `#312E81` | Secondary cinema highlight |
| `--raw-gold-500` | `#CA8A04` | Spotlight gold accent (VIP / marquee) |
| `--raw-gold-400` | `#F5C451` | High-contrast gold text & VIP highlight |
| `--raw-crimson-600` | `#E11D48` | Primary cinema CTA & active focal point |
| `--raw-crimson-500` | `#F43F5E` | Hover state for primary CTA |
| `--raw-emerald-500` | `#10B981` | Healthy API / Available / Success |
| `--raw-amber-500` | `#F59E0B` | Holding seat / Warning / Pending |
| `--raw-ivory-50` | `#F8FAFC` | Primary text (>= 14:1 contrast on night) |
| `--raw-slate-400` | `#94A3B8` | Secondary text (>= 6.2:1 contrast on night) |

### Layer 2 — Semantic Tokens
- Surfaces: `--bg-canvas`, `--bg-surface`, `--bg-elevated`, `--bg-glass`
- Typography: `--text-primary`, `--text-secondary`, `--text-muted`, `--text-on-accent`
- Cinema Domain Status:
  - `--seat-available-bg`, `--seat-available-border`
  - `--seat-vip-bg`, `--seat-vip-border`
  - `--seat-couple-bg`, `--seat-couple-border`
  - `--seat-selected-bg`, `--seat-selected-glow`
  - `--seat-holding-bg`, `--seat-sold-bg`

### Layer 3 — Component Tokens
- `--nav-height: 70px`
- `--radius-sm: 6px`, `--radius-md: 12px`, `--radius-lg: 18px`, `--radius-pill: 9999px`
- `--seat-size: 38px` (responsive `30px` on small mobile viewports)
- `--shadow-card`, `--shadow-gold-glow`, `--shadow-crimson-glow`

---

## 3. Typography (`ui-ux-pro-max` Row 21 — Vietnamese Friendly)

- **Display & UI Sans:** `'Be Vietnam Pro', system-ui, -apple-system, sans-serif` — designed natively for crisp Vietnamese diacritics across all weights (`400`–`800`).
- **Tabular / Technical Mono:** `'JetBrains Mono', ui-monospace, monospace` — used strictly for seat codes (`A1`–`J10`), prices (`117.000 ₫`), hold countdown (`09:59`), invoice codes, and QR hashes (`font-variant-numeric: tabular-nums`).

---

## 4. Accessibility & Interaction Rules

1. **WCAG AA+ Contrast:** Primary text `#F8FAFC` on `#0F0F23` exceeds `15:1`; muted text `#94A3B8` on `#181A2E` exceeds `5.8:1`.
2. **Focus Visibility:** All interactive elements display a `2px solid var(--accent-gold-bright)` outline with `2px` offset on `:focus-visible`.
3. **Reduced Motion:** `@media (prefers-reduced-motion: reduce)` disables hover lifts, pulse animations, and transitions.
4. **Role-Aware Progressive Disclosure:** Navigation tabs and action buttons adapt cleanly to the authenticated JWT role (`Customer`, `Staff`, `Manager`, `Admin`) while preserving clear feedback if an endpoint returns `403 Forbidden`.
5. **Fallback Editorial Posters:** Because seed movies in SQL start with `PosterUrl = NULL`, cards render bespoke genre-coded cinematic marquee posters unless a valid `PosterUrl` image loads cleanly.
