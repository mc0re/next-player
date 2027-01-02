"""A playlist for pictures that no key-free run can set up: the example copy plus a long global parallel "Rain" (after
"Laughter") and a 3D panning effect "Fly over the audience" (after "Pan effect").

Usage: python picture_playlist.py <copy of the example.tpl> <out.tpl>
Write <out.tpl> beside the copy (in <R>\work\Playlists), so the relative path of the sound file holds. The same way a
stop kind or another effect goes into a copy: an element as the example's own, inserted after its neighbour.
"""
import sys

src, dst = sys.argv[1], sys.argv[2]
s = open(src, encoding='utf-8-sig').read()
nl = '\r\n' if '\r\n' in s else '\n'

parallel = '''    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>Rain</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>182126</Duration>
      <FileToPlay>../Source files/danosongs.com-undiscovered-creature-instr.mp3</FileToPlay>
      <IsMuted>false</IsMuted>
      <Volume>0.5</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>0</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
'''.replace('\n', nl)


def pts(lst):
    return ''.join('        <AutomationPoint>%s          <X>%d</X>%s          <Y>%s</Y>%s        </AutomationPoint>%s'
                   % (nl, x, nl, y, nl, nl) for x, y in lst)


effect = ('''    <PlayerAction xsi:type="PlayerActionPanningAutomation">
      <IsEnabled>true</IsEnabled>
      <Name>Fly over the audience</Name>
      <ExecutionType>MainContinuePrev</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>12000</Duration>
      <OperationType>Assign</OperationType>
      <EffectTargetMain>All</EffectTargetMain>
      <EffectTargetParallel>All</EffectTargetParallel>
      <PositionMode>Coordinates</PositionMode>
      <AutomationPointList>
'''.replace('\n', nl) + pts([(0, -1), (4000, 1), (8000, 1), (12000, -1)]) + '      </AutomationPointList>' + nl
          + '      <YPointList>' + nl + pts([(0, 1), (12000, -1)]) + '      </YPointList>' + nl
          + '      <ZPointList>' + nl + pts([(0, 0), (6000, 0.5), (12000, 0)]) + '      </ZPointList>' + nl
          + '    </PlayerAction>' + nl)


def insert_after(text, name, element):
    i = text.index('<Name>%s</Name>' % name)
    j = text.index('</PlayerAction>', i) + len('</PlayerAction>') + len(nl)
    return text[:j] + element + text[j:]


s = insert_after(s, 'Laughter', parallel)
s = insert_after(s, 'Pan effect', effect)
open(dst, 'w', encoding='utf-8-sig', newline='').write(s)
print('written', dst, len(s))
