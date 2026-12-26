Status: 2026-12-26 DONE on `feature/window-frame`; the pressed disabled framed toggles are not committed yet. Verified off-screen and in
the player in all three skins: dark and Rainbow unchanged pixel for pixel, Black and white readable. Open: the
playing state of the round parallel buttons in Black and white (Backlog, needs a design).

# "Black and white" skin: a pressed toggle button looks like an unpressed one

## Goal

In the "Black and white" skin every toggle is readable at a glance - pressed and unpressed, enabled and disabled - as
in the other two skins, whose look does not change.

## Inventory

Brushes are the skin brushes of `WpfTemplates/Skins/Colors.xaml`; "B&W" is the look before the change.

| Control (style, template) | Where | Unpressed / pressed / disabled | Dark, Rainbow | B&W before | After |
|---|---|---|---|---|---|
| Setting toggles (`ToggleImageSettingButtonStyle`, `ToggleSettingButtonTemplate`, `Skins/Buttons.xaml`) | execution type, delay type and reference, set parallel, set slide, sound position mode, effect operation and targets, panning mode, text scroll mode, mute | transparent fill, frame `ActionButtonPlainBrush`, image in its pens' colours (`PlaylistIconPen` = `ActionButtonPlainBrush`, `ExecutionTypePen` = `AttentionBrush`, `EffectThinPen` = `EffectPlainBrush`) / fill `FrameBrush` / whole button at `DisabledElementOpacity` | grey fill under an orange, red or teal (purple) image | frame, image and fill all white: a pressed button is a blank white square (grey when disabled) | image drawn in `BackgroundBrush` over the white fill |
| Text toggles (`ToggleTextButtonStyle`, now `ToggleRectButtonTemplate`) | axis selector X / Y / Z (panning effect, audio position editor), bold / italic in the skin editor | `RectButtonBackgroundBrush` / `RectButtonPressedBackgroundBrush` (both gradients of `SecondaryActionButtonColor`, pressed 0.2 darker) / content at `DisabledTextOpacity` | pressed visibly darker (mean colours 88 apart) | black cannot get darker: the gradients differ by a thin grey band (mean colours 30 apart), pressed = unpressed | pressed filled with `RectButtonTextBrush` (white), content drawn in `RectButtonBackgroundBrush` (black) |
| Image toggles with a frame (`ToggleImageButtonStyle`, now `ToggleRectButtonTemplate`) | start / stop / set next of parallels and effects (pressed = active, next), "Test channel" and "Preview" in editors and settings | as the text toggles | as the text toggles | as the text toggles | as the text toggles |
| Check boxes (`CheckBoxStyle`, `CheckBoxWithTextStyle`, `CheckBoxNoTextStyle`, `Skins/CheckBox.xaml`) | "Enabled", "Stop after", "Scroll", "Hide", "Follow" (Active, Producer, Next), settings pages, channel lists, voice control | empty frame `FrameBrush` / X in `MainTextBrush` / X and text in `DisabledTextBrush` | disabled grey | `DisabledTextColor` = `MainTextColor` = white: disabled = enabled | `DisabledTextColor` #808080 in `Black and white.tps` |
| Round parallel buttons (`ParallelPlayFileButtonStyle`, `ParallelPlayEffectButtonStyle`) | playlist rows (keys 1, 2, 3) | active disc `ProducerButtonBackgroundBrush` / `EffectButtonBackgroundBrush`, playing `ButtonPlayingBackgroundBrush` (`AttentionColor`), inactive ring (`RoundButtonInactiveTemplate`) | playing red | producer, effect and attention all white: playing = active (renders identical) | unchanged: Backlog |
| Tab headers (`TabItemStyle`) | settings dialog, About | selected: 2 DIP underline `MainTextBrush` | readable | readable | unchanged |
| Playlist rows (`PlaylistItemContainerStyle`) | playlist | selected: `SelectedBackgroundBrush` and frame `SelectedFrameBrush`; next: `NextBackgroundBrush`, `NextFrameBrush` | readable | selected: white frame; next: no frame (`NextFrameColor` transparent), shown by its status icon and the "Next" panel | unchanged |
| Caption buttons (`WindowCaptionButtonStyle`) | every window | no checked state; hover and press fill the foreground colour at an opacity; maximize / restore swap the glyph | readable | readable | unchanged |
| Expander, combo box, colour picker toggles | editors, settings | the expander swaps its image, the others open a popup; no pressed look to read | readable | readable | unchanged |

## Decisions

- The cure holds for any skin, without a new skin colour: a toggle takes an inverted pressed look only when its
  pressed look cannot be read, decided from the colours at run time by `ColorsAlikeConverter`
  (`WpfResources/Value converters`): True when a colour of the second value lies within `Tolerance` (RGB distance 48)
  of a colour of the first. A gradient counts as its mean colour along the axis, a drawing image as the brushes and
  pens of its drawings; transparent or missing values give False. Skins whose colours differ keep their look exactly
  (dark and Rainbow renders byte-identical), and a user's own skin with alike colours (an older copy of Black and
  white) is cured as well.
- Setting toggles: inverted when a colour of the image is alike the pressed fill (`FrameBrush`); the image is then
  drawn in `BackgroundBrush` over it.
- Text and image toggles with a frame share the new `ToggleRectButtonTemplate`: inverted when checked and the pressed
  fill is alike the unpressed one; fill `RectButtonTextBrush`, content in `RectButtonBackgroundBrush`.
- A framed toggle that is pressed, inverted and disabled (Start while the action plays, Stop while it is active,
  "Set as next" on the next action) dims the whole box with `DisabledElementOpacity` and keeps its content opaque,
  as a pressed disabled setting toggle does: faded with the presenter, the black content became light grey on the
  white fill, almost white on white.
- The recoloured content is a `Rectangle` (`InvertedContent`) with the content box as `VisualBrush` opacity mask,
  laid over the content in the same cell: one mechanism for images and text, and the disabled and hover opacities of
  the content carry over. The content box has a transparent background, so the brush's bounds are the layout box.
- The comparison is a binding on `InvertedContent.Tag`, read by a trigger with `SourceName`: `ElementName` does not
  resolve in the conditions of template triggers. The setting template binds the content box's `ActualWidth` as a
  third value, which evaluates the comparison again after the layout: the image's brushes are `DynamicResource`
  references and may be resolved only once the image is shown.
- The disabled check boxes are a colour of the skin set alike (`DisabledTextColor` = `MainTextColor`): corrected in
  `Black and white.tps` (#808080, as DarkSkin). This also greys disabled text and disabled speakers in the audio
  position view of that skin, as in the other skins. `SkinConfigurationTest` checks that every shipped skin has the
  two colours different.

## Known limits

- The comparison is evaluated again when a toggle is checked or unchecked (and, for setting toggles, laid out), not
  when skin colours change in place: after loading a skin or editing a colour, a toggle shown at that moment keeps
  its look until it is toggled or the editor is rebuilt (selecting another row does that).
- `Tolerance` 48: the Black and white gradients are 30 apart, DarkSkin and Rainbow 88; a white button colour gives 58
  and keeps the darker pressed look.

## Verification

- `ColorsAlikeConverter_*` tests in `PlayerTests/Common tests/ConverterTest.vb` (including the rect button gradients
  of the three skins built as `Colors.xaml` builds them), `DisabledTextColor_SkinFile_DiffersFromMainText` in
  `SkinConfigurationTest.vb`.
- Off-screen render of every toggle style in every state and skin:
  `C:\Temp\next-player\bw-toggles\scripts\render-toggles.ps1` (Windows PowerShell 5.1, `-STA`; skin colours put into
  `Colors.xaml` as literals, the dictionaries parsed, controls rendered with `RenderTargetBitmap` at 120 DPI). Before
  and after: `C:\Temp\next-player\bw-toggles\round1\offscreen-{before,after}\`.
  Dark and Rainbow: all 96 cells byte-identical. Black and white: exactly the 19 cells of pressed toggles and
  disabled check boxes changed; a pressed X differs from an unpressed one by 357 (mean RGB distance of the
  button's pixels; 24 before), a pressed setting toggle shows its image again.
- Player screenshots of 15 screens per skin (file editors, parallel, volume and panning effects with each axis,
  2D, text action, the five settings pages): `C:\Temp\next-player\bw-toggles\scripts\shots.ps1 -Phase before|after`
  (the before phase runs the copied build `bin-before`), compared by `compare-shots.ps1` per toggle rectangle from UI
  Automation. Dark and Rainbow: all 834 toggle rectangles identical; the only changed pixels are in the message list
  (the loaded playlist's folder name). Black and white: 66 rectangles changed, all of them pressed toggles. No log
  errors, no crash; smoke tests 8 of 8.
- With the player's compiled dictionaries and the real `SkinColorBinding` (skin loaded before the controls, as at a
  start with a stored skin): `C:\Temp\next-player\toggle-bw\round1\scripts\render-real.ps1`; every toggle kind in
  five states (off, on, on with the hover opacity, disabled off / on) and three skins. Before and after the
  pressed-disabled change: DarkSkin and Rainbow sheets identical, Black and white only the five pressed disabled
  framed cells changed (`C:\Temp\next-player\toggle-bw\round1\real-{before,after}\`).
- Not verified: the hover look of the inverted toggles (UI Automation cannot hover); a skin loaded or edited while
  a toggle is shown (see Known limits).
