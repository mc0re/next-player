<?xml version="1.0"?>
<PlayerActionCollection xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns="http://nextplayer.nikitins.dk">
  <Metadata>
    <PlayerName>NexT Player</PlayerName>
    <PlayerVersion>2.1.2.0</PlayerVersion>
    <PlayerLink>http://nextplayer.nikitins.dk</PlayerLink>
    <FileType>Playlist</FileType>
  </Metadata>
  <Items>
    <PlayerAction xsi:type="PlayerActionComment">
      <IsEnabled>true</IsEnabled>
      <Name>Output level smoke test 2. Press NEXT for each section...</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>0</Duration>
      <Description>Test playlist of the UI smoke tests S17 to S25 (.claude/tests/ui/smoke-tests.md). It plays generated tones (make-tones.ps1 writes them into the folder "tones" beside this file) with fixed settings: a stereo file, the item volume and balance, 3D positions, pause and resume, fixed to channels and a stereo file in 3D; then a cross-fade paused in the middle, a main start that ends a pause and a pause during a volume effect. Every section is started with NEXT; in F to H and K the parallels start by themselves, 3 s after the item above, each plays 2.5 s. Wait for the end of a section before the next one.

Two outputs at X -1 (left) and X 1 (right). Expected peak per output: amplitude 0.7071 x volume x the gain of the output (balance 0: 0.7071 on both; -0.5: 0.75 left, 0.4330 right; -1: 0.7071 left, 0 right).</Description>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionComment">
      <IsEnabled>true</IsEnabled>
      <Name>F: stereo file at four balances...</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>0</Duration>
      <Description>"F stereo" plays 441 Hz at 0.7071 on its left channel and 882 Hz at 0.3536 on its right. The left channel goes only to the left output, the right channel only to the right one; the balance moves the image as a whole, each side with the gain of a mono source. Left/right: centre 0.5/0.25, balance -0.5 0.5303/0.1531, balance -1 0.5/0 (the right channel is gone), balance 1 0/0.25.</Description>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>F stereo centre</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/stereo-441Hz-L-882Hz-R-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>0</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>F stereo half left</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>3000</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/stereo-441Hz-L-882Hz-R-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>-0.5</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>F stereo left</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>3000</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/stereo-441Hz-L-882Hz-R-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>-1</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>F stereo right</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>3000</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/stereo-441Hz-L-882Hz-R-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>1</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionComment">
      <IsEnabled>true</IsEnabled>
      <Name>G: item volume and balance...</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>0</Duration>
      <Description>A mono 441 Hz tone at amplitude 0.7071. Left/right: volume 0.8 0.4/0.4, volume 0.2 0.1/0.1, balance -0.5 0.5303/0.3062, balance 0.5 0.3062/0.5303, balance -1 0.5/0, balance 1 0/0.5.</Description>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>G volume 0.8</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/main-441Hz-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>0.8</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>0</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>G volume 0.2</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>3000</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/main-441Hz-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>0.2</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>0</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>G half left</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>3000</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/main-441Hz-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>-0.5</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>G half right</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>3000</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/main-441Hz-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>0.5</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>G left</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>3000</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/main-441Hz-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>-1</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>G right</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>3000</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/main-441Hz-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>1</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionComment">
      <IsEnabled>true</IsEnabled>
      <Name>H: 3D positions...</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>0</Duration>
      <Description>The same tone in 3D (coordinates). The room is 1 m to each side, front and back and 1 m high; the outputs stand at X -1 and 1. Each output's gain falls with its distance to the source (the room's fall-off, 12 dB per doubling by default, blurred near an output), the two together at constant power. Left/right: at the left output (-1, 0, 0) 0.7071/0.007; front right (0.5, 1, 0) 0.2581/0.6583; at the centre (0, 0, 0) 0.5/0.5, 3 dB below a source at an output.</Description>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>H at left output</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/main-441Hz-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Coordinates</SoundPositionMode>
      <Balance>0</Balance>
      <X>-1</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>H front right</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>3000</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/main-441Hz-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Coordinates</SoundPositionMode>
      <Balance>0</Balance>
      <X>0.5</X>
      <Y>1</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>H centre</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>3000</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/main-441Hz-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Coordinates</SoundPositionMode>
      <Balance>0</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionComment">
      <IsEnabled>true</IsEnabled>
      <Name>I: pause and resume...</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>0</Duration>
      <Description>"I main" plays 14 s hard right: 441 Hz at 0.7071 for 10 s, then at 0.3536 (right output 0.5, then 0.25). "I parallel" starts 1 s later and plays 10 s hard left (left output 0.5). Pause 3.5 to 8 s after the start: both outputs fall silent. Resume about 2.5 s later: both come back where they stopped, so the step and the ends come as many seconds after the resume as were left to play, not 10 s after it.</Description>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>I main</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>14000</Duration>
      <FileToPlay>tones/step-441Hz-14s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>1</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>I parallel</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>1000</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>10000</Duration>
      <FileToPlay>tones/parallel-882Hz-10s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>-1</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionComment">
      <IsEnabled>true</IsEnabled>
      <Name>K: fixed to channels, a stereo file in 3D...</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>0</Duration>
      <Description>"Fixed to channels" ignores the stored balance and coordinates (balance -1, X -1 here) and a panning effect ("K pan" sweeps from hard left to hard right): every ticked channel plays at the link's level, factor 1 on each output: the mono tone 0.7071/0.7071, and the stereo file keeps its channels (the links' balance -1 / 1), 0.7071/0.3536. A stereo file in 3D: its channels are two sources 0.5 m apart (the environment's stereo width), each at 0.7071; both outputs take both tones. Peaks left/right: left front (-0.5, 0.5, 0) 0.7244/0.1568, in front (0, 1, 0) 0.5569/0.4751.</Description>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>K fixed mono</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/main-441Hz-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>FixedToChannels</SoundPositionMode>
      <Balance>-1</Balance>
      <X>-1</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionPanningAutomation">
      <IsEnabled>true</IsEnabled>
      <Name>K pan</Name>
      <ExecutionType>MainContinuePrev</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>2500</Duration>
      <OperationType>Assign</OperationType>
      <EffectTargetMain>Last</EffectTargetMain>
      <EffectTargetParallel>None</EffectTargetParallel>
      <PositionMode>Balance</PositionMode>
      <AutomationPointList>
        <AutomationPoint>
          <X>0</X>
          <Y>-1</Y>
        </AutomationPoint>
        <AutomationPoint>
          <X>2500</X>
          <Y>1</Y>
        </AutomationPoint>
      </AutomationPointList>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>K fixed stereo</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>3000</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/stereo-441Hz-L-882Hz-R-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>FixedToChannels</SoundPositionMode>
      <Balance>1</Balance>
      <X>1</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>K stereo 3D left front</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>3000</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/stereo-441Hz-L-882Hz-R-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Coordinates</SoundPositionMode>
      <Balance>0</Balance>
      <X>-0.5</X>
      <Y>0.5</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>K stereo 3D front</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>3000</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2500</Duration>
      <FileToPlay>tones/stereo-441Hz-L-882Hz-R-2.5s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Coordinates</SoundPositionMode>
      <Balance>0</Balance>
      <X>0</X>
      <Y>1</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionComment">
      <IsEnabled>true</IsEnabled>
      <Name>L: cross-fade, paused in the middle...</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>0</Duration>
      <Description>"L fading out" plays 15 s hard left (left output 0.5). "L fading in" cross-fades in 10 s before its end, hard right: over 10 s the left output falls from 0.5 to 0 and the right one rises from 0 to 0.5 (linear: the two add up to 0.5). Pause in the middle: both stand; resume: both go on from where they stood. 2 s after the cross-fade pause again, then start "M main": the paused "L fading in" stops (the right output stays silent).</Description>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>L fading out</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>15000</Duration>
      <FileToPlay>tones/main-441Hz-15s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>-1</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>L fading in</Name>
      <ExecutionType>MainCrossFade</ExecutionType>
      <DelayType>TimedBeforeEnd</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>10000</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>20000</Duration>
      <FileToPlay>tones/parallel-882Hz-20s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>1</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionComment">
      <IsEnabled>true</IsEnabled>
      <Name>M: pause during a volume effect...</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>0</Duration>
      <Description>"M main" plays 15 s hard left. "M fade" starts with it: 1 for 2 s, then down to 0.25 in 9 s (left output 0.5 to 0.125). Pause during the fall: the level stands; resume: it goes on falling from there and reaches 0.125 as many seconds after the resume as the fall had left.</Description>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>M main</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>15000</Duration>
      <FileToPlay>tones/main-441Hz-15s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
      <IsMuted>false</IsMuted>
      <Volume>1</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>-1</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionEffect">
      <IsEnabled>true</IsEnabled>
      <Name>M fade</Name>
      <ExecutionType>MainContinuePrev</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>15000</Duration>
      <OperationType>ChainMultiply</OperationType>
      <EffectTargetMain>All</EffectTargetMain>
      <EffectTargetParallel>All</EffectTargetParallel>
      <AutomationPointList>
        <AutomationPoint>
          <X>0</X>
          <Y>1</Y>
        </AutomationPoint>
        <AutomationPoint>
          <X>2000</X>
          <Y>1</Y>
        </AutomationPoint>
        <AutomationPoint>
          <X>11000</X>
          <Y>0.25</Y>
        </AutomationPoint>
      </AutomationPointList>
    </PlayerAction>
  </Items>
  <UseSettingsForManual>true</UseSettingsForManual>
  <PresentationFile>
    <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
  </PresentationFile>
  <AudioLogicalChannels>
    <AudioLogicalChannel>
      <Channel>1</Channel>
      <Description>Whole scene</Description>
      <IsEnabled>true</IsEnabled>
    </AudioLogicalChannel>
  </AudioLogicalChannels>
  <EnvironmentList>
    <PlaylistEnvironmentConfiguration>
      <Name>Default</Name>
      <AudioOutput>
        <Physical>
          <AudioPhysicalChannel>
            <Channel>1</Channel>
            <Description>Left</Description>
            <IsEnabled>true</IsEnabled>
            <AudioInterface xsi:type="WaveOutAudioInterface">
              <Channels>2</Channels>
              <DeviceNumber>-1</DeviceNumber>
            </AudioInterface>
            <DeviceChannel>1</DeviceChannel>
            <Volume>1</Volume>
            <Delay>0</Delay>
            <ReversedPhase>false</ReversedPhase>
            <X>-1</X>
            <Y>0</Y>
            <Z>0</Z>
          </AudioPhysicalChannel>
          <AudioPhysicalChannel>
            <Channel>2</Channel>
            <Description>Right</Description>
            <IsEnabled>true</IsEnabled>
            <AudioInterface xsi:type="WaveOutAudioInterface">
              <Channels>2</Channels>
              <DeviceNumber>-1</DeviceNumber>
            </AudioInterface>
            <DeviceChannel>2</DeviceChannel>
            <Volume>1</Volume>
            <Delay>0</Delay>
            <ReversedPhase>false</ReversedPhase>
            <X>1</X>
            <Y>0</Y>
            <Z>0</Z>
          </AudioPhysicalChannel>
        </Physical>
        <Links>
          <IsEnabled>true</IsEnabled>
          <Logical>1</Logical>
          <Physical>1</Physical>
          <Volume>1</Volume>
          <Delay>0</Delay>
          <ReversedPhase>false</ReversedPhase>
          <MappingCollection>
            <AudioChannelLinkMapping>
              <NofChannels>2</NofChannels>
              <Panning>-1</Panning>
              <MappingList>
                <AudioChannelMappingItem>
                  <IsSet>true</IsSet>
                </AudioChannelMappingItem>
                <AudioChannelMappingItem>
                  <IsSet>true</IsSet>
                </AudioChannelMappingItem>
              </MappingList>
            </AudioChannelLinkMapping>
            <AudioChannelLinkMapping>
              <NofChannels>1</NofChannels>
              <Panning>-1</Panning>
              <MappingList>
                <AudioChannelMappingItem>
                  <IsSet>true</IsSet>
                </AudioChannelMappingItem>
              </MappingList>
            </AudioChannelLinkMapping>
          </MappingCollection>
        </Links>
        <Links>
          <IsEnabled>true</IsEnabled>
          <Logical>1</Logical>
          <Physical>2</Physical>
          <Volume>1</Volume>
          <Delay>0</Delay>
          <ReversedPhase>false</ReversedPhase>
          <MappingCollection>
            <AudioChannelLinkMapping>
              <NofChannels>2</NofChannels>
              <Panning>1</Panning>
              <MappingList>
                <AudioChannelMappingItem>
                  <IsSet>true</IsSet>
                </AudioChannelMappingItem>
                <AudioChannelMappingItem>
                  <IsSet>true</IsSet>
                </AudioChannelMappingItem>
              </MappingList>
            </AudioChannelLinkMapping>
            <AudioChannelLinkMapping>
              <NofChannels>1</NofChannels>
              <Panning>1</Panning>
              <MappingList>
                <AudioChannelMappingItem>
                  <IsSet>true</IsSet>
                </AudioChannelMappingItem>
              </MappingList>
            </AudioChannelLinkMapping>
          </MappingCollection>
        </Links>
      </AudioOutput>
      <Room>
        <XLeft>1</XLeft>
        <XRight>1</XRight>
        <YFront>1</YFront>
        <YBack>1</YBack>
        <ZAbove>1</ZAbove>
        <ZBelow>0</ZBelow>
        <AudienceLeft>0</AudienceLeft>
        <AudienceRight>0</AudienceRight>
        <AudienceFront>0</AudienceFront>
        <AudienceBack>0</AudienceBack>
      </Room>
    </PlaylistEnvironmentConfiguration>
  </EnvironmentList>
</PlayerActionCollection>
