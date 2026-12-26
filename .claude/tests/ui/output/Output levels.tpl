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
      <Name>Output level smoke test. Press NEXT for each section...</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>0</Duration>
      <Description>Test playlist of the UI smoke tests S9 to S16 (.claude/tests/ui/smoke-tests.md). It plays generated tones (make-tones.ps1 writes them into the folder "tones" beside this file): 441 Hz on the main line, 882 Hz on the parallels, all at amplitude 0.7071, all mono, panned. Every section is started with NEXT and ends by itself; wait for its end before the next one.

Expected peak per output (two outputs, constant-power panning): centre 0.5 x volume on each side, hard left 0.5 x volume on the left and nothing on the right.</Description>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionComment">
      <IsEnabled>true</IsEnabled>
      <Name>A: main and parallel. Press 1 two seconds after the start...</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>0</Duration>
      <Description>"A main" plays 15 s in the centre at volume 0.5: 0.25 on both outputs. The parallel "A parallel" (button 1) plays 2 s hard left at volume 1: the left output rises to 0.5 while it plays, the right stays at 0.25.</Description>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>A main</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>15000</Duration>
      <FileToPlay>tones/main-441Hz-15s.wav</FileToPlay>
      <FileTimestamp>0001-01-01T00:00:00</FileTimestamp>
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
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>A parallel</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>2000</Duration>
      <FileToPlay>tones/parallel-882Hz-2s.wav</FileToPlay>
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
      <Name>B: volume effect on the main...</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>0</Duration>
      <Description>"B main" plays 10 s in the centre at volume 1. "B volume" starts with it: 1 for 2 s, down to 0.25 in 2 s, 0.25 for 2 s, up to 1 in 2 s, then 1. Both outputs: 0.5, 0.125, 0.5.</Description>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>B main</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>10000</Duration>
      <FileToPlay>tones/main-441Hz-10s.wav</FileToPlay>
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
    <PlayerAction xsi:type="PlayerActionEffect">
      <IsEnabled>true</IsEnabled>
      <Name>B volume</Name>
      <ExecutionType>MainContinuePrev</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>10000</Duration>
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
          <X>4000</X>
          <Y>0.25</Y>
        </AutomationPoint>
        <AutomationPoint>
          <X>6000</X>
          <Y>0.25</Y>
        </AutomationPoint>
        <AutomationPoint>
          <X>8000</X>
          <Y>1</Y>
        </AutomationPoint>
        <AutomationPoint>
          <X>10000</X>
          <Y>1</Y>
        </AutomationPoint>
      </AutomationPointList>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionComment">
      <IsEnabled>true</IsEnabled>
      <Name>C: panning effect on the main...</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>0</Duration>
      <Description>"C main" plays 10 s at volume 1. "C pan" starts with it: hard left for 2 s, to the centre in 2 s, centre for 2 s, to hard right in 2 s, then hard right. Left/right: 0.5/0, 0.5/0.5, 0/0.5.</Description>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>C main</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>10000</Duration>
      <FileToPlay>tones/main-441Hz-10s.wav</FileToPlay>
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
    <PlayerAction xsi:type="PlayerActionPanningAutomation">
      <IsEnabled>true</IsEnabled>
      <Name>C pan</Name>
      <ExecutionType>MainContinuePrev</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>10000</Duration>
      <OperationType>Assign</OperationType>
      <EffectTargetMain>All</EffectTargetMain>
      <EffectTargetParallel>All</EffectTargetParallel>
      <PositionMode>Balance</PositionMode>
      <AutomationPointList>
        <AutomationPoint>
          <X>0</X>
          <Y>-1</Y>
        </AutomationPoint>
        <AutomationPoint>
          <X>2000</X>
          <Y>-1</Y>
        </AutomationPoint>
        <AutomationPoint>
          <X>4000</X>
          <Y>0</Y>
        </AutomationPoint>
        <AutomationPoint>
          <X>6000</X>
          <Y>0</Y>
        </AutomationPoint>
        <AutomationPoint>
          <X>8000</X>
          <Y>1</Y>
        </AutomationPoint>
        <AutomationPoint>
          <X>10000</X>
          <Y>1</Y>
        </AutomationPoint>
      </AutomationPointList>
      <YPointList />
      <ZPointList />
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionComment">
      <IsEnabled>true</IsEnabled>
      <Name>D: volume effect on a parallel...</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>0</Duration>
      <Description>"D main" plays 15 s hard right at volume 1: 0.5 on the right only. "D parallel" starts by itself 2 s later, plays 10 s hard left at volume 1, and "D volume" acts on it alone: 1 for 2 s, down to 0.25 in 2 s, 0.25 for 2 s, up to 1 in 2 s, then 1. Left: 0, 0.5, 0.125, 0.5, 0. Right: 0.5 all the time.</Description>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>D main</Name>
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
      <Balance>1</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>D parallel</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>2000</DelayBefore>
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
    <PlayerAction xsi:type="PlayerActionEffect">
      <IsEnabled>true</IsEnabled>
      <Name>D volume</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>10000</Duration>
      <OperationType>ChainMultiply</OperationType>
      <EffectTargetMain>None</EffectTargetMain>
      <EffectTargetParallel>Last</EffectTargetParallel>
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
          <X>4000</X>
          <Y>0.25</Y>
        </AutomationPoint>
        <AutomationPoint>
          <X>6000</X>
          <Y>0.25</Y>
        </AutomationPoint>
        <AutomationPoint>
          <X>8000</X>
          <Y>1</Y>
        </AutomationPoint>
        <AutomationPoint>
          <X>10000</X>
          <Y>1</Y>
        </AutomationPoint>
      </AutomationPointList>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionComment">
      <IsEnabled>true</IsEnabled>
      <Name>E: panning effect on a parallel, then reset...</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>0</Duration>
      <Description>"E carrier" is 20 s of silence: it only starts its parallel. "E parallel" starts by itself 1 s later and plays 15 s at volume 1; "E pan" acts on it alone: hard left for 2 s, to the centre in 2 s, centre for 2 s, to hard right in 2 s, then hard right. Left/right: 0.5/0, 0.5/0.5, 0/0.5. Reset the list during the last part: both outputs fall silent at once.</Description>
    </PlayerAction>
    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>E carrier</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>20000</Duration>
      <FileToPlay>tones/silence-20s.wav</FileToPlay>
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
      <Name>E parallel</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>1000</DelayBefore>
      <HasDuration>true</HasDuration>
      <Duration>15000</Duration>
      <FileToPlay>tones/parallel-882Hz-15s.wav</FileToPlay>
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
    <PlayerAction xsi:type="PlayerActionPanningAutomation">
      <IsEnabled>true</IsEnabled>
      <Name>E pan</Name>
      <ExecutionType>Parallel</ExecutionType>
      <DelayType>TimedFromStart</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
      <HasDuration>false</HasDuration>
      <Duration>10000</Duration>
      <OperationType>Assign</OperationType>
      <EffectTargetMain>None</EffectTargetMain>
      <EffectTargetParallel>Last</EffectTargetParallel>
      <PositionMode>Balance</PositionMode>
      <AutomationPointList>
        <AutomationPoint>
          <X>0</X>
          <Y>-1</Y>
        </AutomationPoint>
        <AutomationPoint>
          <X>2000</X>
          <Y>-1</Y>
        </AutomationPoint>
        <AutomationPoint>
          <X>4000</X>
          <Y>0</Y>
        </AutomationPoint>
        <AutomationPoint>
          <X>6000</X>
          <Y>0</Y>
        </AutomationPoint>
        <AutomationPoint>
          <X>8000</X>
          <Y>1</Y>
        </AutomationPoint>
        <AutomationPoint>
          <X>10000</X>
          <Y>1</Y>
        </AutomationPoint>
      </AutomationPointList>
      <YPointList />
      <ZPointList />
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
