# Website Persona

## Creative direction

A restrained cinema poster translated into a web experience. The visual identity is built from a near-black oxblood ground and a narrow range of warm golds. It should feel embossed, tactile, period-inspired, and deliberate rather than saturated or decorative for its own sake.

Preserve these defining traits:

- A single light source from the upper left.
- Gold highlights on upper-left edges and bronze shadows on lower-right edges.
- A strong central axis and clear hierarchy: brand, object, then tagline.
- Double borders, corner flourishes, and ornamental linework used with restraint.
- No pure black and almost no pure white; paper white is reserved for ticket-like details.

## Extracted palette

| Role | Hex | Use |
| --- | --- | --- |
| Background / ink | `#331A1E` | Near-black oxblood ground; red undertone |
| Deep maroon | `#592B25` | Reel bodies and projector housing |
| Gold highlight | `#E6C295` | Brightest strokes and upper-left light |
| Gold mid | `#D6A770` | Primary line weight |
| Gold shadow | `#BB8758` | Engraving fill and hatching |
| Bronze | `#986A4F` / `#774C33` | Shadow transitions and decorative depth |
| Paper white | `#FCFCFC` | Rarely used, mainly ticket stubs |

## Recommended web tokens

```css
:root {
  /* surfaces */
  --bg: #2A1418;
  --surface: #331A1E;
  --surface-2: #46211F;
  --border: #592B25;

  /* gold ramp */
  --gold-100: #F2DCB8;
  --gold-200: #E6C295;
  --gold-400: #D6A770;
  --gold-600: #BB8758;
  --gold-800: #774C33;

  /* introduced interaction colors */
  --accent: #C8452F;
  --paper: #F7F1E4;
}
```

Use `--gold-800` for decoration only, never for text. The darker `--bg` is intentional so `--gold-200` has stronger body-text contrast.

## Material treatment

Gold should not appear flat. Use the same upper-left light direction for buttons, rules, and embossed details:

```css
background: linear-gradient(145deg, #F2DCB8 0%, #D6A770 45%, #986A4F 100%);
```

Add a subtle paper-grain overlay at roughly 3-5% opacity over the background. Avoid heavy texture that interferes with reading.

## Typography

- Display: a heavy brush or casual script for the wordmark.
- Headings: a condensed slab such as Alfa Slab One or Bevan.
- Subheads: Playfair Display or another restrained display serif.
- Body: a neutral sans-serif; keep period styling in the ornament and display treatment, not every paragraph.

## Accessibility and responsive rules

- `#D6A770` on `#331A1E` is approximately 6.4:1 and works for body text.
- `#986A4F` on `#331A1E` is approximately 3.2:1 and should remain decorative or be used only at large sizes.
- The introduced `--accent` gives interactive elements and active states a clearly clickable difference from the gold system.
- Dense ornamental linework becomes unclear below roughly 400px. Use a simplified mark in headers and on mobile.
- Keep text and controls readable; do not use mid-tone bronze as small text.

## Experience decision to make early

Choose between:

1. A fully dark site using oxblood surfaces throughout.
2. Oxblood hero and navigation sections with `--paper` reading surfaces for long-form movie writing.

The second option is likely more comfortable for extended reading while preserving the poster identity in high-impact areas.
