Status: 2026-12-25 OPEN, not started. Next: Wendy, after the panning effect editor.

# "Black and white" skin: a pressed toggle button looks like an unpressed one

## Goal

In the "Black and white" skin a pressed toggle button must be told apart from an unpressed one at a glance, as in
the other two skins.

## Known

- The user (2026-12-25): the pressed "X" toggle button is indistinguishable from an unpressed one in this skin.
- Anna, from reading the code: a checked `ToggleImageSettingButtonStyle` button fills with `FrameBrush`, which is
  white in this skin, under a white image, so the image of every checked setting toggle disappears
  (`NextPlayer/Skins/Buttons.xaml:248`). The other toggle styles (`ToggleTextButtonStyle`, the round toggles) are
  not checked yet.
- Seen in the panning effect editor (`C:\Temp\next-player\panning-effect\round3\bw-*.png`, Wendy): the pressed
  operation and mode buttons and the targets buttons are plain white squares (the image is gone, so which one is
  pressed is readable only by elimination); in the axis selector (`ToggleTextButtonStyle`, X / Y / Z) the pressed
  letter looks exactly like the other two.

## Open questions

- Which toggle styles are affected: all of them have to be looked at in this skin, pressed and unpressed, enabled
  and disabled.
- The cure: other colours in the skin file (`NextPlayer/Resources/Skins/*.tps`), or a pressed look that does not
  depend on colour (inverted image, a frame).
