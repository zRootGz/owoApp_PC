# Contract: Mini / Compact Mode Layout & Transition

**Feature**: Hands-Free Quality of Life  
**Spec**: [specs/006-hands-free-qol/spec.md](file:///d:/Downloads/owoUI/specs/006-hands-free-qol/spec.md)  
**Date**: 2026-11-22

---

## 1. Window Dimensions Contract

| Mode | Width | Height | MinSize | Resizable |
|---|---|---|---|---|
| **Normal** | `360` px | `540` px | `(360, 480)` | Fixed (None) |
| **Mini** | `360` px | `105` px | `(360, 105)` | Fixed (None) |

---

## 2. Component Visibility Matrix

| Component | Normal Mode | Mini Mode | Notes |
|---|---|---|---|
| `_headerPanel` | **Visible** (38px) | **Visible** (38px) | Window drag retained |
| `_titleLabel` | **Visible** | **Visible** (Short text: "OwO Mini") | Compact title |
| `_btnMiniMode` | **Visible** (`🗕`) | **Visible** (`🗖`) | Toggle icon changes |
| `_btnAudioToggle` | **Visible** | **Visible** | Sound toggle retained |
| `_btnResetAll` | **Visible** | **Hidden** | Free up header space |
| `_btnMinimize` | **Visible** | **Visible** | Window minimize |
| `_btnClose` | **Visible** | **Visible** | Window close |
| `_tabBarPanel` | **Visible** (36px) | **Hidden** (0px) | Tabs hidden |
| `_statusPanel` | **Visible** (24px) | **Hidden** (0px) | Discord status bar hidden |
| `_scrollPanel` | **Visible** (DockStyle.Fill) | **Hidden** | Secondary groups hidden |
| `_miniContainer` | **Hidden** | **Visible** (Height = 52px) | Holds the 2 primary buttons |

---

## 3. Mini Button Layout Specification

Inside `_miniContainer` (Parent: `StreamDeckControl`, Width = `336` px, Height = `52` px):
- Content X = 8 px, Y = 6 px, Gap = 8 px.
- Button Height = 38 px.
- Button Width = `(336 - 16 - 8) / 2` = `152` px each.
- **Button 1**: `_btnMiniCombo` ("⚡ Combo [F1]", Primary = `true`)
- **Button 2**: `_btnMiniPray` ("Pray [F2]", Primary = `false`)
- Both buttons are bound to `_cooldownManager` and mirror live countdown seconds.
