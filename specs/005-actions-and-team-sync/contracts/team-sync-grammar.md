# Clipboard Grammar: Realistic OwO Team & Full Zoo Parsing

## 1. Multi-line Active Battle Team Grammar (`owot`)

### Discord Real Format:
```text
[1]  snowman
Lvl 18 (49%) • HP 1200 • DMG 350 • DEF 150 • Weapon 39%G59KWX    54.2%
[2]  tiger2
Lvl 45 (12%) • HP 2000 • DMG 500 • DEF 250
[3]  cow
Lvl 30 (90%) • HP 2500 • DMG 150 • DEF 300 • Weapon G7UM0G    89.5%
```

### Regular Expression:
```regex
\[(?<slot>[1-3])\]\s*(?:<a?:[a-zA-Z0-9_\-]+:\d+>|:[a-zA-Z0-9_\-]+:)?\s*(?<pet>[a-zA-Z0-9_\-]+)\r?\n(?:Lvl\s+\d+|[^\r\n]*?)(?:(?<weaponId>[A-Z0-9]{6})\s+[\d.]+%)?
```

### Extraction Logic:
- `slot`: Digit `1`, `2`, or `3`
- `pet`: Species identifier (e.g. `snowman`, `tiger2`, `cow`)
- `weaponId`: 6-character alphanumeric code immediately followed by percentage or space (e.g. `G59KWX`, `G7UM0G`)

### Fallback Single-line Grammar:
```regex
^\s*(?<slot>[1-3])\.\s*(?:<a?:[a-zA-Z0-9_\-]+:\d+>|:[a-zA-Z0-9_\-]+:)?\s*\*\*(?<name>[^*]+)\*\*(?:[ \t]+.*?(?:`(?<weapon>[A-Z0-9]{4,12})`|\[(?<weapon>[A-Z0-9]{4,12})\]))?
```

---

## 2. Zoo Emote Grammar (`owozoo`)

### Rarity Header Grammar:
```regex
^<a?:(?<rarity>[a-z]+):\d+>
```
Matches `<a:gem:123456789>` (Gem tier), `<:fabled:123456789>`, etc.

### Pet Emote Token Grammar:
```regex
(?::(?<name>[a-zA-Z0-9_\-]+):|<a?:(?<name>[a-zA-Z0-9_\-]+):\d+>)\s*(?<count>[⁰¹²³⁴⁵⁶⁷⁸⁹]+|\d+)
```

### Conversion & Filtering Rules:
1. `count`: Superscript `⁰⁰⁰` or standard `0` converted to integer `0`.
2. Allow `count >= 0`.
3. Discard placeholder: `name.Equals("question", StringComparison.OrdinalIgnoreCase) || name.Equals("?")`.
4. Rarity Ranking: `gem (8) > fabled (7) > legendary (6) > mythic (5) > epic (4) > rare (3) > uncommon (2) > common (1)`.
